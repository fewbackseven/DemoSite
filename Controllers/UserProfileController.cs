using DemoSite.Contracts.User;
using DemoSite.Data;
using DemoSite.Mappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DemoSite.Controllers
{
    [ApiController]
    [Route("api/userprofile")]
    [Authorize]
    public class UserProfileController : ControllerBase
    {
        private readonly IUserProfileRepository _repository;
        private readonly ILogger<UserProfileController> _logger;

        public UserProfileController(
            IUserProfileRepository repository,
            ILogger<UserProfileController> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        [HttpGet("id/{id:guid}")]
        public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        {
            if (!TryGetCurrentUserId(out var currentUserId) || id != currentUserId)
            {
                _logger.LogWarning("Profile read denied for user {UserId} and profile {ProfileId}",
                    User.FindFirstValue(ClaimTypes.NameIdentifier), id);
                return Forbid();
            }

            var profile = await _repository.GetByIdAsync(id, ct);
            if (profile == null)
            {
                _logger.LogInformation("Profile {ProfileId} was not found", id);
                return NotFound();
            }
            return Ok(UserProfileMapper.ToResponse(profile));
        }

        [HttpGet("email/{email}")]
        public async Task<IActionResult> GetByEmail(string email, CancellationToken ct)
        {
            var currentEmail = User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(currentEmail) ||
                !string.Equals(email.Trim(), currentEmail, StringComparison.OrdinalIgnoreCase))
                return Forbid();

            var profile = await _repository.GetByEmailAsync(email, ct);
            if (profile == null) return NotFound();
            return Ok(UserProfileMapper.ToResponse(profile));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] UpdateUserProfileRequest profile, CancellationToken ct)
        {
            if (!TryGetCurrentUserId(out var userId))
                return Unauthorized();

            if (await _repository.GetByIdAsync(userId, ct) != null)
                return Conflict("A profile already exists for this user.");

            var userProfile = UserProfileMapper.ToUserProfile(profile);
            userProfile.Id = userId;
            userProfile.Email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            userProfile.UserName = User.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
            userProfile.CreatedAtUtc = DateTime.UtcNow;
            userProfile.UpdatedAtUtc = DateTime.UtcNow;

            var created = await _repository.CreateAsync(userProfile, ct);
            if (created is null)
            {
                _logger.LogError("Profile creation returned no profile for user {UserId}", userId);
                return Problem("The profile could not be created.");
            }

            _logger.LogInformation("Profile created for user {UserId}", userId);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, UserProfileMapper.ToResponse(created));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserProfileRequest profile, CancellationToken ct)
        {
            if (!TryGetCurrentUserId(out var currentUserId) || id != currentUserId)
            {
                _logger.LogWarning("Profile update denied for user {UserId} and profile {ProfileId}",
                    User.FindFirstValue(ClaimTypes.NameIdentifier), id);
                return Forbid();
            }

            var userProfile = UserProfileMapper.ToUserProfile(profile);
            var existing = await _repository.GetByIdAsync(id, ct);
            if (existing == null) return NotFound();

            userProfile.Id = existing.Id;
            userProfile.Email = existing.Email;
            userProfile.UserName = existing.UserName;
            userProfile.CreatedAtUtc = existing.CreatedAtUtc;
            userProfile.UpdatedAtUtc = DateTime.UtcNow;

            var updated = await _repository.UpdateAsync(userProfile, ct);
            if (updated is null)
            {
                _logger.LogWarning("Profile update failed because profile {ProfileId} was not found", id);
                return NotFound();
            }

            _logger.LogInformation("Profile updated for user {UserId}", currentUserId);
            return Ok(UserProfileMapper.ToResponse(updated));
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        {
            if (!TryGetCurrentUserId(out var currentUserId) || id != currentUserId)
            {
                _logger.LogWarning("Profile deletion denied for user {UserId} and profile {ProfileId}",
                    User.FindFirstValue(ClaimTypes.NameIdentifier), id);
                return Forbid();
            }

            var success = await _repository.DeleteAsync(id, ct);
            if (!success) return NotFound();
            _logger.LogInformation("Profile deleted for user {UserId}", currentUserId);
            return NoContent();
        }

        private bool TryGetCurrentUserId(out Guid userId)
        {
            return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
        }
    }
}
