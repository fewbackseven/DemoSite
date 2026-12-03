using DemoSite.Domain.Entities;
using MongoDB.Driver;

namespace DemoSite.Data
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly IMongoClient _client;
        private readonly IMongoCollection<RefreshToken> _tokens;

        public RefreshTokenRepository(IMongoClient client, IMongoDatabase db)
        {
            _client = client;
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

        public async Task<bool> RotateAsync(
            string tokenHash,
            RefreshToken replacement,
            CancellationToken ct = default)
        {
            using var session = await _client.StartSessionAsync(cancellationToken: ct);

            return await session.WithTransactionAsync(
                async (transactionSession, transactionCt) =>
                {
                    var now = DateTime.UtcNow;
                    var filter = Builders<RefreshToken>.Filter.And(
                        Builders<RefreshToken>.Filter.Eq(t => t.TokenHash, tokenHash),
                        Builders<RefreshToken>.Filter.Eq(t => t.UserId, replacement.UserId),
                        Builders<RefreshToken>.Filter.Eq(t => t.RevokedAtUtc, null),
                        Builders<RefreshToken>.Filter.Gt(t => t.ExpiresAtUtc, now));
                    var update = Builders<RefreshToken>.Update
                        .Set(t => t.RevokedAtUtc, now)
                        .Set(t => t.ReplacedByTokenId, replacement.Id.ToString());

                    var result = await _tokens.UpdateOneAsync(
                        transactionSession,
                        filter,
                        update,
                        cancellationToken: transactionCt);

                    if (result.MatchedCount != 1)
                        return false;

                    await _tokens.InsertOneAsync(
                        transactionSession,
                        replacement,
                        cancellationToken: transactionCt);

                    return true;
                },
                cancellationToken: ct);
        }

        public async Task<RefreshToken> CreateAsync(RefreshToken token, CancellationToken ct = default)
        {
            if (token.Id == Guid.Empty)
                throw new ArgumentException("A refresh token ID must be assigned before insertion.", nameof(token));

            await _tokens.InsertOneAsync(token, cancellationToken: ct);
            return token;
        }

        public Task EnsureIndexesAsync(CancellationToken ct = default)
        {
            var models = new[]
            {
                new CreateIndexModel<RefreshToken>(
                    Builders<RefreshToken>.IndexKeys.Ascending(t => t.TokenHash),
                    new CreateIndexOptions { Name = "ux_refresh_tokens_token_hash", Unique = true })
            };

            return _tokens.Indexes.CreateManyAsync(models, ct);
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