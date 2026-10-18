namespace DemoSite.Contracts.Auth
{
    public sealed class AuthResponse
    {
        public string AccessToken { get; init; } = string.Empty;
        public DateTime ExpiresAtUtc { get; init; }

        public AuthResponse(string accessToken, DateTime expiresAtUtc)
        {
            AccessToken = accessToken;
            ExpiresAtUtc = expiresAtUtc;
        }

        public AuthResponse() { }
    }
}