namespace DemoSite.Config
{
    public class JwtOptions
    {
        public string Issuer { get; init; } = default!;
        public string Audience { get; init; } = default!;
        public string Key { get; init; } = default!;
        public int AccessTokenMinutes { get; init; } = 30;
        public int RefreshTokenDays { get; init; } = 7;
    }

}
