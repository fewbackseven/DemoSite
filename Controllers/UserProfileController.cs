using DemoSite.Contracts.User;
using DemoSite.Data;
using DemoSite.Domain.Entities;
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

        public UserProfileController(IUserProfileRepository repository)
        {
            _repository = repository;
        }

        // GET: api/userprofile/{id}
        [HttpGet("id/{id}")]
        public async Task<IActionResult> GetById(string id, CancellationToken ct)
        {
            var profile = await _repository.GetByIdAsync(id, ct);
            if (profile == null) return NotFound();
            return Ok(UserProfileMapper.ToResponse(profile));
        }

        // GET: api/userprofile/{email}
        [HttpGet("email/{email}")]
        public async Task<IActionResult> GetByEmail(string email, CancellationToken ct)
        {
            var profile = await _repository.GetByEmailAsync(email, ct);
            if (profile == null) return NotFound();
            return Ok(UserProfileMapper.ToResponse(profile));
        }

        // POST: api/userprofile
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] UpdateUserProfileRequest profile, CancellationToken ct)
        {
            var userProfile = UserProfileMapper.ToUserProfile(profile);
            userProfile.Id = Guid.NewGuid(); // Ensure ID is set
            userProfile.CreatedAtUtc = DateTime.UtcNow;
            userProfile.UpdatedAtUtc = DateTime.UtcNow;

            var created = await _repository.CreateAsync(userProfile, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        // PUT: api/userprofile/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] UpdateUserProfileRequest profile, CancellationToken ct)
        {
            var userProfile = UserProfileMapper.ToUserProfile(profile);
            var existing = await _repository.GetByIdAsync(id, ct);
            if (existing == null) return NotFound();

            userProfile.Id = existing.Id;
            userProfile.Email = existing.Email;
            userProfile.UserName = existing.UserName;
            userProfile.CreatedAtUtc = existing.CreatedAtUtc;
            userProfile.UpdatedAtUtc = DateTime.UtcNow;

            var updated = await _repository.UpdateAsync(userProfile, ct);
            return Ok(updated);
        }

        // DELETE: api/userprofile/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id, CancellationToken ct)
        {
            var success = await _repository.DeleteAsync(id, ct);
            if (!success) return NotFound();
            return NoContent();
        }
    }
}
