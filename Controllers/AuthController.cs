using DemoSite.Data;
using DemoSite.Domain.Entities;
using DemoSite.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using DemoSite.Contracts.Auth;

namespace DemoSite.Controllers
{

    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IUserRepository _users;
        private readonly ITokenService _tokens;
        private readonly IRefreshTokenRepository _refreshTokens;
        private readonly IUserProfileRepository _userProfileRepository;
        private readonly IPasswordDecryptionService _passwordDecryption;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<AuthController> _logger;

        private const string RefreshCookieName = "refresh_token";

        public AuthController(
            IUserRepository users,
            ITokenService tokens,
            IRefreshTokenRepository refreshTokens,
            IUserProfileRepository userProfileRepository,
            IPasswordDecryptionService passwordDecryption,
            IWebHostEnvironment environment,
            ILogger<AuthController> logger)
        {
            _users = users;
            _tokens = tokens;
            _refreshTokens = refreshTokens;
            _userProfileRepository = userProfileRepository;
            _passwordDecryption = passwordDecryption;
            _environment = environment;
            _logger = logger;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting("register")]
        public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequests req, CancellationToken ct)
        {
            string password;
            try
            {
                password = _passwordDecryption.Decrypt(req.Password);
            }
            catch (PasswordDecryptionException ex)
            {
                _logger.LogWarning("Registration failed for request {RequestId}: encrypted password could not be decrypted. {Reason}",
                    HttpContext.TraceIdentifier, ex.Message);
                return BadRequest(ex.Message);
            }

            if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.UserName))
            {
                _logger.LogWarning("Registration failed for request {RequestId}: email or username was missing.",
                    HttpContext.TraceIdentifier);
                return BadRequest("Email and username are required.");
            }

            if (password.Length < 12 || password.Length > 128)
            {
                _logger.LogWarning("Registration failed for request {RequestId}: password did not meet the 12 to 128 character requirement.",
                    HttpContext.TraceIdentifier);
                return BadRequest("Password must be between 12 and 128 characters.");
            }

            if (await _users.EmailExistsAsync(req.Email, ct))
            {
                _logger.LogWarning("Registration failed for request {RequestId}: email is already in use.",
                    HttpContext.TraceIdentifier);
                return Conflict("Email already in use.");
            }

            if (await _users.UserNameExistsAsync(req.UserName, ct))
            {
                _logger.LogWarning("Registration failed for request {RequestId}: username is already in use.",
                    HttpContext.TraceIdentifier);
                return Conflict("UserName already in use.");
            }

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = req.Email.Trim(),
                UserName = req.UserName.Trim(),
                PasswordHash = Hashing.HashPassword(password),
                Roles = ["User"],
                CreatedAtUtc = DateTime.UtcNow
            };

            await _users.CreateAsync(user, ct);


            var profile = new UserProfile
            {
                Id = user.Id,
                Email = user.Email,
                UserName = user.UserName,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            await _userProfileRepository.CreateAsync(profile, ct);

            var (accessToken, accessExpiresAtUtc) = _tokens.GenerateAccessToken(user);
            var (rawRefreshToken, refreshExpiresAtUtc) = _tokens.GenerateRawRefreshToken();

            var device = Request.Headers["User-Agent"].ToString();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            var refreshToken = _tokens.GenerateRefreshToken(user.Id.ToString(), rawRefreshToken, refreshExpiresAtUtc, device, ipAddress);
            await _refreshTokens.CreateAsync(refreshToken, ct);

            SetRefreshCookie(rawRefreshToken, refreshExpiresAtUtc);
            _logger.LogInformation("User registered with user ID {UserId}", user.Id);
            return Ok(new AuthResponse(accessToken, accessExpiresAtUtc));
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("login")]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequests req, CancellationToken ct)
        {
            string password;
            try
            {
                password = _passwordDecryption.Decrypt(req.Password);
            }
            catch (PasswordDecryptionException ex)
            {
                _logger.LogWarning("Login failed for request {RequestId}: encrypted password could not be decrypted. {Reason}",
                    HttpContext.TraceIdentifier, ex.Message);
                return BadRequest(ex.Message);
            }

            // 1. Input Validation
            if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("Login failed for request {RequestId}: email or password was missing.",
                    HttpContext.TraceIdentifier);
                return Unauthorized("Invalid credentials.");
            }

            // 2. Retrieve User from Database
           var user = await _users.GetByEmailAsync(req.Email, ct);
            if (user == null)
            {
                _logger.LogWarning("Login failed for request {RequestId}: no account matched the submitted email.",
                    HttpContext.TraceIdentifier);
                return Unauthorized("Invalid credentials.");
            }

            // 3. Verify Password Hash
            // Use the BCrypt.Net.Next library's Verify method to compare the plain text password with the stored hash.
            if (!Hashing.VerifyPassword(password, user.PasswordHash))
            {
                _logger.LogWarning("Login failed for request {RequestId}: password verification failed.",
                    HttpContext.TraceIdentifier);
                return Unauthorized("Invalid credentials.");
            }

            // 4. Generate and Return JWT Token
            var (accessToken, accessExpiresAtUtc) = _tokens.GenerateAccessToken(user);
            var (rawRefreshToken, refreshExpiresAtUtc) = _tokens.GenerateRawRefreshToken();

            var device = Request.Headers["User-Agent"].ToString();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            var refreshToken = _tokens.GenerateRefreshToken(user.Id.ToString(), rawRefreshToken, refreshExpiresAtUtc, device, ipAddress);
            await _refreshTokens.CreateAsync(refreshToken, ct);

            SetRefreshCookie(rawRefreshToken, refreshExpiresAtUtc);
            _logger.LogInformation("User logged in with user ID {UserId}", user.Id);
            return Ok(new AuthResponse(accessToken, accessExpiresAtUtc));
        }

        [HttpGet("public-key")]
        [AllowAnonymous]
        public ActionResult<string> PublicKey()
        {
            return Content(_passwordDecryption.GetPublicKeyPem(), "text/plain");
        }


        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshToken(CancellationToken ct)
        {
            if (!Request.Cookies.TryGetValue(RefreshCookieName, out var rawRefreshToken) ||
                string.IsNullOrWhiteSpace(rawRefreshToken))
            {
                return Unauthorized("Refresh token is required.");
            }

            var tokenHash = Hashing.Sha256(rawRefreshToken);
            var existingToken = await _refreshTokens.GetByTokenHashAsync(tokenHash, ct);
            var now = DateTime.UtcNow;

            if (existingToken == null || existingToken.ExpiresAtUtc <= now || existingToken.RevokedAtUtc != null)
                return Unauthorized("Invalid or expired refresh token.");

            var user = await _users.GetByIdAsync(existingToken.UserId, ct);
            if (user is null)
                return Unauthorized("Invalid refresh token.");

            var (rawToken, expiresAtUtc) = _tokens.GenerateRawRefreshToken();
            var device = Request.Headers["User-Agent"].ToString();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            var newRefreshToken = _tokens.GenerateRefreshToken(existingToken.UserId, rawToken, expiresAtUtc, device, ipAddress);
            if (!await _refreshTokens.RotateAsync(tokenHash, newRefreshToken, ct))
                return Unauthorized("Invalid or expired refresh token.");

            var (accessToken, accessExpiresAtUtc) = _tokens.GenerateAccessToken(user);
            SetRefreshCookie(rawToken, expiresAtUtc);
            _logger.LogInformation("Refresh token rotated for user ID {UserId}", existingToken.UserId);

            return Ok(new AuthResponse(accessToken, accessExpiresAtUtc));
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout(CancellationToken ct)
        {
            if (Request.Cookies.TryGetValue(RefreshCookieName, out var rawRefreshToken) &&
                !string.IsNullOrWhiteSpace(rawRefreshToken))
            {
                var tokenHash = Hashing.Sha256(rawRefreshToken);
                var existingToken = await _refreshTokens.GetByTokenHashAsync(tokenHash, ct);

                if (existingToken is not null && existingToken.RevokedAtUtc is null)
                {
                    existingToken.RevokedAtUtc = DateTime.UtcNow;
                    await _refreshTokens.UpdateAsync(existingToken, ct);
                }
            }

            Response.Cookies.Delete(RefreshCookieName, new CookieOptions
            {
                HttpOnly = true,
                Secure = IsSecureCookie,
                SameSite = SameSiteMode.None,
                Path = "/api/auth"
            });

            return Ok();
        }

        [HttpPost("logout-all")]
        [Authorize]
        public async Task<IActionResult> LogoutAll(CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            await _refreshTokens.DeleteAllForUserAsync(userId, ct);
            Response.Cookies.Delete(RefreshCookieName, new CookieOptions
            {
                HttpOnly = true,
                Secure = IsSecureCookie,
                SameSite = SameSiteMode.None,
                Path = "/api/auth"
            });
            return Ok();
        }

        private bool IsSecureCookie => !_environment.IsDevelopment() || Request.IsHttps;

        private void SetRefreshCookie(string token, DateTime expiresAtUtc)
        {
            Response.Cookies.Append(RefreshCookieName, token, new CookieOptions
            {
                HttpOnly = true,
                Secure = IsSecureCookie,
                SameSite = SameSiteMode.None,
                Expires = new DateTimeOffset(expiresAtUtc),
                Path = "/api/auth"
            });
        }

    }
}