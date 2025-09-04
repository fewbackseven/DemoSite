using DemoSite.Domain.Entities;
using MongoDB.Driver;

namespace DemoSite.Data
{
    public class UserRepository : IUserRepository
    {
        private readonly IMongoCollection<User> _users;
        private static readonly Collation CaseInsensitive = new("en", strength: CollationStrength.Secondary);

        public UserRepository(IMongoDatabase db)
        {
            _users = db.GetCollection<User>("users");
        }

        public Task<User?> GetByIdAsync(string id, CancellationToken ct = default)
        {
            return _users.Find(u => u.Id == Guid.Parse(id)).FirstOrDefaultAsync(ct);
        }

        public async Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
        {
            var filter = Builders<User>.Filter.Eq(u => u.Email, email);
            using var cur = await _users.FindAsync(filter, new FindOptions<User> { Collation = CaseInsensitive }, ct);
            return await cur.FirstOrDefaultAsync(ct);
        }

        public async Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default)
        {
            var filter = Builders<User>.Filter.Eq(u => u.UserName, userName);
            using var cur = await _users.FindAsync(filter, new FindOptions<User> { Collation = CaseInsensitive }, ct);
            return await cur.FirstOrDefaultAsync(ct);
        }

        public async Task<bool> EmailExistsAsync(string email, CancellationToken ct = default)
        {
            var filter = Builders<User>.Filter.Eq(u => u.Email, email);
            var count = await _users.CountDocumentsAsync(filter, new CountOptions { Collation = CaseInsensitive }, ct);
            return count > 0;
        }

        public async Task<bool> UserNameExistsAsync(string userName, CancellationToken ct = default)
        {
            var filter = Builders<User>.Filter.Eq(u => u.UserName, userName);
            var count = await _users.CountDocumentsAsync(filter, new CountOptions { Collation = CaseInsensitive }, ct);
            return count > 0;
        }

        public async Task<User> CreateAsync(User user, CancellationToken ct = default)
        {
            await _users.InsertOneAsync(user, cancellationToken: ct);
            return user;
        }

        public Task UpdateAsync(User user, CancellationToken ct = default) =>
            _users.ReplaceOneAsync(u => u.Id == user.Id, user, cancellationToken: ct);

        public Task EnsureIndexesAsync(CancellationToken ct = default)
        {
            var models = new[]
            {
                new CreateIndexModel<User>(
                    Builders<User>.IndexKeys.Ascending(u => u.Email),
                    new CreateIndexOptions { Name = "ux_users_email", Unique = true, Collation = CaseInsensitive }),
                new CreateIndexModel<User>(
                    Builders<User>.IndexKeys.Ascending(u => u.UserName),
                    new CreateIndexOptions { Name = "ux_users_username", Unique = true, Collation = CaseInsensitive })
            };
            return _users.Indexes.CreateManyAsync(models, ct);
        }
    }
}