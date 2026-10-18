using DemoSite.Domain.Entities;

namespace DemoSite.Data
{

    public interface IUserProfileRepository
    {
        Task<UserProfile?> CreateAsync(UserProfile user, CancellationToken ct = default);
        Task<UserProfile?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<UserProfile?> UpdateAsync(UserProfile user, CancellationToken ct = default);
        Task<UserProfile?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }

}
