using DemoSite.Domain.Entities;
using MongoDB.Driver;

namespace DemoSite.Data
{

    public interface IRefreshTokenRepository
    {
        Task<RefreshToken?> GetByIdAsync(string id, CancellationToken ct = default);
        Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default);
        Task<List<RefreshToken>> GetByUserIdAsync(string userId, CancellationToken ct = default);
        Task<bool> RotateAsync(string tokenHash, RefreshToken replacement, CancellationToken ct = default);
        Task<RefreshToken> CreateAsync(RefreshToken token, CancellationToken ct = default);
        Task EnsureIndexesAsync(CancellationToken ct = default);
        Task UpdateAsync(RefreshToken token, CancellationToken ct = default);
        Task DeleteAsync(string id, CancellationToken ct = default);
        Task DeleteAllForUserAsync(string userId, CancellationToken ct = default);
        Task<DeleteResult> DeleteManyAsync(FilterDefinition<RefreshToken> filter, CancellationToken ct = default);

    }

}
