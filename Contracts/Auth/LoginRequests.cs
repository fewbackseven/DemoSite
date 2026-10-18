using System.ComponentModel.DataAnnotations;

namespace DemoSite.Contracts.Auth
{
    public sealed record LoginRequests
    {
        [Required, EmailAddress, StringLength(254)]
        public string Email { get; init; } = string.Empty;

        [Required]
        public string Password { get; init; } = string.Empty;
    }
}
