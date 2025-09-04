using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DemoSite.Domain.Entities
{
    public class RefreshToken
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid Id { get; set; } = default!;

        [BsonRepresentation(BsonType.String)]
        public string UserId { get; set; } = default!;

        public string TokenHash { get; set; } = default!;
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? RevokedAtUtc { get; set; }
        public string? ReplacedByTokenId { get; set; }

        public string? Device { get; set; }
        public string? IpAddress { get; set; }
    }

}
