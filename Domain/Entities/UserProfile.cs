using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace DemoSite.Domain.Entities
{
    public class UserProfile
    {
        [BsonId]
        [BsonRepresentation(BsonType.String)]
        public Guid Id { get; set; }
        public string Email { get; set; }
        public string UserName { get; set; }

        // Personal Info
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }

        // Contact Info
        public string PhoneNumber { get; set; }
        public string AlternatePhoneNumber { get; set; }
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string PostalCode { get; set; }
        public string Country { get; set; }

        // Government IDs
        public string AadhaarNumber { get; set; }
        public string PANNumber { get; set; }

        // Profile Settings
        public string ProfilePictureUrl { get; set; }
        public string TimeZone { get; set; }
        public string LanguagePreference { get; set; }

        // Metadata
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

}
