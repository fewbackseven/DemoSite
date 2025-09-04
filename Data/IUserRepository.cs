using DemoSite.Domain.Entities;

namespace DemoSite.Data
{
    public interface IUserRepository
    {
        Task<User?> GetByIdAsync(string id, CancellationToken ct = default);
        Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default);
        Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
        Task<bool> UserNameExistsAsync(string userName, CancellationToken ct = default);
        Task<User> CreateAsync(User user, CancellationToken ct = default);
        Task UpdateAsync(User user, CancellationToken ct = default);
        Task EnsureIndexesAsync(CancellationToken ct = default);
    }
}