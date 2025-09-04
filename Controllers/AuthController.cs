using DemoSite.Data;
using DemoSite.Domain.Entities;
using DemoSite.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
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

        public AuthController(IUserRepository users, ITokenService tokens, IRefreshTokenRepository refreshTokens, IUserProfileRepository userProfileRepository)
        {
            _users = users;
            _tokens = tokens;
            _refreshTokens = refreshTokens;
            _userProfileRepository = userProfileRepository;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequests req, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(req.Email) ||
                string.IsNullOrWhiteSpace(req.UserName) ||
                string.IsNullOrWhiteSpace(req.Password))
                return BadRequest("Email, UserName and Password are required.");

            if (await _users.EmailExistsAsync(req.Email, ct))
                return Conflict("Email already in use.");

            if (await _users.UserNameExistsAsync(req.UserName, ct))
                return Conflict("UserName already in use.");

            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = req.Email.Trim(),
                UserName = req.UserName.Trim(),
                PasswordHash = Hashing.HashPassword(req.Password),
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

            await _userProfileRepository.CreateAsync(profile);

            var (accessToken, accessExpiresAtUtc) = _tokens.GenerateAccessToken(user);
            var (rawRefreshToken, refreshExpiresAtUtc) = _tokens.GenerateRawRefreshToken();

            var device = Request.Headers["User-Agent"].ToString();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            var refreshToken = _tokens.GenerateRefreshToken(user.Id.ToString(), rawRefreshToken, refreshExpiresAtUtc, device, ipAddress);
            await _refreshTokens.CreateAsync(refreshToken, ct);

            return Ok(new AuthResponse(accessToken, accessExpiresAtUtc, rawRefreshToken, refreshExpiresAtUtc));
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequests req, CancellationToken ct)
        {
            // 1. Input Validation
            if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
            {
                // Return a generic error message to prevent leaking user information.
                return Unauthorized("Invalid credentials.");
            }

            // 2. Retrieve User from Database
            var user = await _users.GetByEmailAsync(req.Email, ct);
            if (user == null)
            {
                // Return a generic error message for security.
                return Unauthorized("Invalid credentials.");
            }

            // 3. Verify Password Hash
            // Use the BCrypt.Net.Next library's Verify method to compare the plain text password with the stored hash.
            if (!Hashing.VerifyPassword(req.Password, user.PasswordHash))
            {
                // Return a generic error message.
                return Unauthorized("Invalid credentials.");
            }

            // 4. Generate and Return JWT Token
            var (accessToken, accessExpiresAtUtc) = _tokens.GenerateAccessToken(user);
            var (rawRefreshToken, refreshExpiresAtUtc) = _tokens.GenerateRawRefreshToken();

            var device = Request.Headers["User-Agent"].ToString();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            var refreshToken = _tokens.GenerateRefreshToken(user.Id.ToString(), rawRefreshToken, refreshExpiresAtUtc, device, ipAddress);
            await _refreshTokens.CreateAsync(refreshToken, ct);

            return Ok(new AuthResponse(accessToken, accessExpiresAtUtc, rawRefreshToken, refreshExpiresAtUtc));
        }



        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshRequest request, CancellationToken ct)
        {
            var tokenHash = Hashing.Sha256(request.RefreshToken);
            var existingToken = await _refreshTokens.GetByTokenHashAsync(tokenHash, ct);

            if (existingToken == null || existingToken.ExpiresAtUtc < DateTime.UtcNow || existingToken.RevokedAtUtc != null)
                return Unauthorized("Invalid or expired refresh token.");

            var (rawToken, expiresAtUtc) = _tokens.GenerateRawRefreshToken();
            var device = Request.Headers["User-Agent"].ToString();
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();

            var newRefreshToken = _tokens.GenerateRefreshToken(existingToken.UserId, rawToken, expiresAtUtc, device, ipAddress);

            existingToken.RevokedAtUtc = DateTime.UtcNow;
            existingToken.ReplacedByTokenId = newRefreshToken.Id.ToString();

            await _refreshTokens.UpdateAsync(existingToken, ct);
            await _refreshTokens.CreateAsync(newRefreshToken, ct);

            var user = await _users.GetByIdAsync(existingToken.UserId, ct);

            string accessToken = String.Empty;
            DateTime accessExpiresAtUtc = DateTime.MinValue;

            if (user != null)
                 (accessToken, accessExpiresAtUtc) = _tokens.GenerateAccessToken(user);

            return Ok(new AuthResponse(accessToken, accessExpiresAtUtc, rawToken, expiresAtUtc));
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
        {
            var tokenHash = Hashing.Sha256(request.RefreshToken);
            var existingToken = await _refreshTokens.GetByTokenHashAsync(tokenHash, ct);

            if (existingToken == null || existingToken.RevokedAtUtc != null)
                return Ok(); // Already revoked or doesn't exist — treat as success for security

            existingToken.RevokedAtUtc = DateTime.UtcNow;
            await _refreshTokens.UpdateAsync(existingToken, ct);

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
            return Ok();
        }

    }
}