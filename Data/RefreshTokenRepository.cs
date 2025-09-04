using DemoSite.Domain.Entities;
using MongoDB.Driver;

namespace DemoSite.Data
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly IMongoCollection<RefreshToken> _tokens;

        public RefreshTokenRepository(IMongoDatabase db)
        {
            _tokens = db.GetCollection<RefreshToken>("refresh_tokens");
        }

        public Task<RefreshToken?> GetByIdAsync(string id, CancellationToken ct = default)
        {
            return _tokens.Find(t => t.Id == Guid.Parse(id)).FirstOrDefaultAsync(ct);
        }

        public Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken ct = default)
        {
            return _tokens.Find(t => t.TokenHash == tokenHash).FirstOrDefaultAsync(ct);
        }

        public async Task<List<RefreshToken>> GetByUserIdAsync(string userId, CancellationToken ct = default)
        {
            var filter = Builders<RefreshToken>.Filter.Eq(t => t.UserId, userId);
            using var cur = await _tokens.FindAsync(filter, cancellationToken: ct);
            return await cur.ToListAsync(ct);
        }

        public async Task<RefreshToken> CreateAsync(RefreshToken token, CancellationToken ct = default)
        {
            token.Id = Guid.NewGuid();
            await _tokens.InsertOneAsync(token, cancellationToken: ct);
            return token;
        }

        public Task UpdateAsync(RefreshToken token, CancellationToken ct = default)
        {
            return _tokens.ReplaceOneAsync(t => t.Id == token.Id, token, cancellationToken: ct);
        }

        public Task DeleteAsync(string id, CancellationToken ct = default)
        {
            return _tokens.DeleteOneAsync(t => t.Id == Guid.Parse(id), ct);
        }

        public Task DeleteAllForUserAsync(string userId, CancellationToken ct = default)
        {
            return _tokens.DeleteManyAsync(t => t.UserId == userId, ct);
        }
        public Task<DeleteResult> DeleteManyAsync(FilterDefinition<RefreshToken> filter, CancellationToken ct = default)
        {
            return _tokens.DeleteManyAsync(filter, ct);
        }

    }
} 