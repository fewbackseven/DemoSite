using DemoSite.Data;
using DemoSite.Domain.Entities;
using MongoDB.Driver;

namespace DemoSite.Services
{
    public class TokenCleanupService:BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<TokenCleanupService> _logger;

        public TokenCleanupService(IServiceScopeFactory scopeFactory, ILogger<TokenCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var refreshTokenRepo = scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();
                    await CleanupExpiredTokens(refreshTokenRepo, stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error during token cleanup.");
                }

                await Task.Delay(TimeSpan.FromHours(6), stoppingToken); // Run every 6 hours
            }
        }

        private async Task CleanupExpiredTokens(IRefreshTokenRepository repo, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var filter = Builders<RefreshToken>.Filter.Or(
                Builders<RefreshToken>.Filter.Lt(t => t.ExpiresAtUtc, now),
                Builders<RefreshToken>.Filter.Ne(t => t.RevokedAtUtc, null)
            );

            var result = await repo.DeleteManyAsync(filter, ct);
            _logger.LogInformation("Deleted {Count} expired/revoked refresh tokens.", result.DeletedCount);
        }

    }
}
