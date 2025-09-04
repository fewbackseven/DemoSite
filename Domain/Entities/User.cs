using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DemoSite.Domain.Entities
{
    public class User
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid Id { get; set; } = default!;

        public string Email { get; set; } = default!;
        public string NormalizedEmail { get; set; } = default!;
        public string UserName { get; set; } = default!;
        public string NormalizedUserName { get; set; } = default!;

        public string PasswordHash { get; set; } = default!;
        public bool EmailConfirmed { get; set; }

        public bool LockoutEnabled { get; set; } = true;
        public DateTimeOffset? LockoutEnd { get; set; }
        public int AccessFailedCount { get; set; }

        public List<string> Roles { get; set; } = new();

        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

}