using System.ComponentModel.DataAnnotations;

namespace DemoSite.Contracts.Auth
{
    public sealed record RegisterRequests
    {
        [Required, EmailAddress, StringLength(254)]
        public string Email { get; init; } = string.Empty;

        [Required, StringLength(50, MinimumLength = 3)]
        [RegularExpression("^[A-Za-z0-9._-]+$", ErrorMessage = "Username contains invalid characters.")]
        public string UserName { get; init; } = string.Empty;

        [Required]
        public string Password { get; init; } = string.Empty;
    }
}
