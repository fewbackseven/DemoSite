using DemoSite.Domain.Entities;
using MongoDB.Bson;
using MongoDB.Driver;

namespace DemoSite.Data;

public sealed class LocationRepository : ILocationRepository
{
    private readonly IMongoCollection<Location> _locations;

    public LocationRepository(IMongoDatabase database)
    {
        _locations = database.GetCollection<Location>("locations");
    }

    public Task EnsureIndexesAsync(CancellationToken ct = default)
    {
        var index = new CreateIndexModel<Location>(
            Builders<Location>.IndexKeys.Geo2DSphere(location => location.LocationPoint),
            new CreateIndexOptions { Name = "ix_locations_location_2dsphere" });

        return _locations.Indexes.CreateOneAsync(index, cancellationToken: ct);
    }

    public async Task<IReadOnlyList<Location>> GetPublishedInBoundsAsync(
        double west,
        double south,
        double east,
        double north,
        CancellationToken ct = default)
    {
        var boundary = new BsonArray
        {
            new BsonArray { west, south },
            new BsonArray { east, south },
            new BsonArray { east, north },
            new BsonArray { west, north },
            new BsonArray { west, south }
        };
        var polygon = new BsonDocument
        {
            { "type", "Polygon" },
            { "coordinates", new BsonArray { boundary } }
        };
        var boundsFilter = new BsonDocumentFilterDefinition<Location>(
            new BsonDocument(
                "location",
                new BsonDocument(
                    "$geoWithin",
                    new BsonDocument("$geometry", polygon))));
        var filter = Builders<Location>.Filter.Eq(location => location.IsArchived, false) &
                     boundsFilter;
        var sort = Builders<Location>.Sort
            .Descending(location => location.CreatedAtUtc)
            .Ascending(location => location.Id);

        return await _locations.Find(filter).Sort(sort).ToListAsync(ct);
    }

    public async Task<Location> CreateAsync(Location location, CancellationToken ct = default)
    {
        await _locations.InsertOneAsync(location, cancellationToken: ct);
        return location;
    }

    public Task<Location?> UpdateAsync(Location location, CancellationToken ct = default)
    {
        var filter = Builders<Location>.Filter.And(
            Builders<Location>.Filter.Eq(existing => existing.Id, location.Id),
            Builders<Location>.Filter.Eq(existing => existing.IsArchived, false));
        var update = Builders<Location>.Update
            .Set(existing => existing.Title, location.Title)
            .Set(existing => existing.Description, location.Description)
            .Set(existing => existing.Category, location.Category)
            .Set(existing => existing.Address, location.Address)
            .Set(existing => existing.LocationPoint, location.LocationPoint)
            .Set(existing => existing.UpdatedBy, location.UpdatedBy)
            .Set(existing => existing.UpdatedAtUtc, location.UpdatedAtUtc);

        return _locations.FindOneAndUpdateAsync(
            filter,
            update,
            new FindOneAndUpdateOptions<Location>
            {
                ReturnDocument = ReturnDocument.After
            },
            ct);
    }

    public async Task<LocationArchiveResult> ArchiveAsync(
        Guid id,
        string actorId,
        DateTime archivedAtUtc,
        CancellationToken ct = default)
    {
        var filter = Builders<Location>.Filter.And(
            Builders<Location>.Filter.Eq(location => location.Id, id),
            Builders<Location>.Filter.Eq(location => location.IsArchived, false));
        var update = Builders<Location>.Update
            .Set(location => location.IsArchived, true)
            .Set(location => location.ArchivedBy, actorId)
            .Set(location => location.ArchivedAtUtc, archivedAtUtc);
        var archived = await _locations.FindOneAndUpdateAsync(
            filter,
            update,
            new FindOneAndUpdateOptions<Location>
            {
                ReturnDocument = ReturnDocument.After
            },
            ct);

        if (archived is not null)
            return LocationArchiveResult.Archived;

        var exists = await _locations.Find(location => location.Id == id)
            .Project(location => (bool?)location.IsArchived)
            .FirstOrDefaultAsync(ct);

        return exists.HasValue
            ? LocationArchiveResult.AlreadyArchived
            : LocationArchiveResult.NotFound;
    }
}
