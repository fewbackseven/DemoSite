using DemoSite.Domain.Entities;
using MongoDB.Driver;

namespace DemoSite.Data
{
    public class UserProfileRepository : IUserProfileRepository
    {
        private readonly IMongoCollection<UserProfile> _profiles;

        public UserProfileRepository(IMongoDatabase db)
        {
            _profiles = db.GetCollection<UserProfile>("user_profiles");
        }

        public async Task<UserProfile?> CreateAsync(UserProfile user, CancellationToken ct = default)
        {
            await _profiles.InsertOneAsync(user, cancellationToken: ct);
            return user;
        }

        public async Task<UserProfile?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return await _profiles.Find(p => p.Id == id).FirstOrDefaultAsync(ct);
        }

        public async Task<UserProfile?> GetByEmailAsync(string email, CancellationToken ct = default)
        {
            return await _profiles.Find(p => p.Email == email).FirstOrDefaultAsync(ct);
        }

        public async Task<UserProfile?> UpdateAsync(UserProfile user, CancellationToken ct = default)
        {
            var filter = Builders<UserProfile>.Filter.Eq(p => p.Id, user.Id);
            var result = await _profiles.ReplaceOneAsync(filter, user, cancellationToken: ct);
            return result.IsAcknowledged && result.MatchedCount == 1 ? user : null;
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var result = await _profiles.DeleteOneAsync(p => p.Id == id, ct);
            return result.DeletedCount > 0;
        }
    }
}