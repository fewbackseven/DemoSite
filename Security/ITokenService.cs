using DemoSite.Domain.Entities;

namespace DemoSite.Security
{

    public interface ITokenService
    {
        (string accessToken, DateTime accessExpiresAtUtc) GenerateAccessToken(User user);
        RefreshToken GenerateRefreshToken(string userId, string rawToken, DateTime expiresAtUtc, string? device, string? ipAddress);
        (string rawToken, DateTime expiresAtUtc) GenerateRawRefreshToken();

    }

}
