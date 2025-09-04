namespace DemoSite.Contracts.Auth
{
    public class AuthResponse
    {
        public string AccessToken { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public string? RefreshToken { get; set; }
        public DateTime? RefreshExpiresAtUtc { get; set; }

        public AuthResponse(
            string accessToken,
            DateTime expiresAtUtc,
            string? refreshToken = null,
            DateTime? refreshExpiresAtUtc = null
        )
        {
            AccessToken = accessToken;
            ExpiresAtUtc = expiresAtUtc;
            RefreshToken = refreshToken;
            RefreshExpiresAtUtc = refreshExpiresAtUtc;
        }

        // Optional: parameterless constructor for model binding or deserialization
        public AuthResponse() { }
    }
}