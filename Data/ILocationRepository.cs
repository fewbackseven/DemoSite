using DemoSite.Domain.Entities;

namespace DemoSite.Data;

public interface ILocationRepository
{
    Task EnsureIndexesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Location>> GetPublishedInBoundsAsync(
        double west,
        double south,
        double east,
        double north,
        CancellationToken ct = default);
    Task<Location> CreateAsync(Location location, CancellationToken ct = default);
    Task<Location?> UpdateAsync(Location location, CancellationToken ct = default);
    Task<LocationArchiveResult> ArchiveAsync(
        Guid id,
        string actorId,
        DateTime archivedAtUtc,
        CancellationToken ct = default);
}

public enum LocationArchiveResult
{
    Archived,
    AlreadyArchived,
    NotFound
}
