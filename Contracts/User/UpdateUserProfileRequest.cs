using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace DemoSite.Contracts.User
{
    public sealed class UpdateUserProfileRequest : IValidatableObject
    {
        [Required, StringLength(100)]
        public string FirstName { get; set; } = string.Empty;
        [StringLength(100)]
        public string? LastName { get; set; }
        [RegularExpression("^[A-Za-z][A-Za-z .'-]*$", ErrorMessage = "Gender contains invalid characters.")]
        [StringLength(30)]
        public string? Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }

        [RegularExpression("^\\+?[0-9 ()-]+$", ErrorMessage = "Phone number contains invalid characters.")]
        [StringLength(30)]
        public string? PhoneNumber { get; set; }
        [RegularExpression("^\\+?[0-9 ()-]+$", ErrorMessage = "Phone number contains invalid characters.")]
        [StringLength(30)]
        public string? AlternatePhoneNumber { get; set; }
        [StringLength(200)]
        public string? AddressLine1 { get; set; }
        [StringLength(200)]
        public string? AddressLine2 { get; set; }
        [StringLength(100)]
        public string? City { get; set; }
        [StringLength(100)]
        public string? State { get; set; }
        [RegularExpression("^[A-Za-z0-9 -]+$", ErrorMessage = "Postal code contains invalid characters.")]
        [StringLength(20)]
        public string? PostalCode { get; set; }
        [RegularExpression("^[A-Z]{2}$", ErrorMessage = "Country must be a two-letter country code.")]
        [StringLength(2, MinimumLength = 2)]
        public string? Country { get; set; }
             
        [RegularExpression("^[2-9][0-9]{11}$", ErrorMessage = "Aadhaar number must contain 12 digits.")]
        [StringLength(12, MinimumLength = 12)]
        public string? AadhaarNumber { get; set; }
        [RegularExpression("^[A-Z]{5}[0-9]{4}[A-Z]$", ErrorMessage = "PAN number has an invalid format.")]
        [StringLength(10, MinimumLength = 10)]
        public string? PANNumber { get; set; }

        [Url, StringLength(500)]
        public string? ProfilePictureUrl { get; set; }
        [StringLength(100)]
        public string? TimeZone { get; set; }
        [StringLength(20)]
        public string? LanguagePreference { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DateOfBirth.HasValue && DateOfBirth.Value.Date > DateTime.UtcNow.Date)
            {
                yield return new ValidationResult(
                    "Date of birth cannot be in the future.",
                    new[] { nameof(DateOfBirth) });
            }

            if (!string.IsNullOrWhiteSpace(PostalCode) && string.IsNullOrWhiteSpace(Country))
            {
                yield return new ValidationResult(
                    "Country is required when a postal code is supplied.",
                    new[] { nameof(Country), nameof(PostalCode) });
            }

            if (!string.IsNullOrWhiteSpace(ProfilePictureUrl) &&
                Uri.TryCreate(ProfilePictureUrl, UriKind.Absolute, out var uri) &&
                uri.Scheme != Uri.UriSchemeHttps)
            {
                yield return new ValidationResult(
                    "Profile picture URL must use HTTPS.",
                    new[] { nameof(ProfilePictureUrl) });
            }
        }
    }

}
