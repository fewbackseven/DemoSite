using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using DemoSite.Contracts.Locations;
using DemoSite.Data;
using DemoSite.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver.GeoJsonObjectModel;

namespace DemoSite.Controllers;

[ApiController]
[Route("api/locations")]
public sealed class LocationsController : ControllerBase
{
    private readonly ILocationRepository _repository;
    private readonly ILogger<LocationsController> _logger;

    public LocationsController(
        ILocationRepository repository,
        ILogger<LocationsController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<LocationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<LocationResponse>>> Get(
        [FromQuery, Required, Range(-180, 180)] double? west,
        [FromQuery, Required, Range(-90, 90)] double? south,
        [FromQuery, Required, Range(-180, 180)] double? east,
        [FromQuery, Required, Range(-90, 90)] double? north,
        CancellationToken ct)
    {
        if (!west.HasValue || !south.HasValue || !east.HasValue || !north.HasValue)
            return ValidationProblem(ModelState);

        if (!double.IsFinite(west.Value) || !double.IsFinite(south.Value) ||
            !double.IsFinite(east.Value) || !double.IsFinite(north.Value))
        {
            ModelState.AddModelError("bounds", "Bounding box coordinates must be finite numbers.");
        }

        if (west.Value >= east.Value)
            ModelState.AddModelError("east", "East must be greater than west.");

        if (south.Value >= north.Value)
            ModelState.AddModelError("north", "North must be greater than south.");

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var locations = await _repository.GetPublishedInBoundsAsync(
            west.Value,
            south.Value,
            east.Value,
            north.Value,
            ct);
        return Ok(locations.Select(ToResponse).ToArray());
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(LocationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LocationResponse>> Create(
        [FromBody] LocationUpsertRequest request,
        CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId))
            return Unauthorized();

        var now = DateTime.UtcNow;
        var location = new Location
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Category = NormalizeOptional(request.Category),
            Address = NormalizeOptional(request.Address),
            LocationPoint = CreatePoint(request.Latitude!.Value, request.Longitude!.Value),
            CreatedBy = actorId,
            UpdatedBy = actorId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            IsArchived = false
        };

        var created = await _repository.CreateAsync(location, ct);
        _logger.LogInformation(
            "Location {LocationId} created by actor {ActorId}; correlation {CorrelationId}",
            created.Id,
            actorId,
            HttpContext.TraceIdentifier);

        return StatusCode(StatusCodes.Status201Created, ToResponse(created));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(LocationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LocationResponse>> Update(
        Guid id,
        [FromBody] LocationUpsertRequest request,
        CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId))
            return Unauthorized();

        var location = new Location
        {
            Id = id,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Category = NormalizeOptional(request.Category),
            Address = NormalizeOptional(request.Address),
            LocationPoint = CreatePoint(request.Latitude!.Value, request.Longitude!.Value),
            UpdatedBy = actorId,
            UpdatedAtUtc = DateTime.UtcNow
        };
        var updated = await _repository.UpdateAsync(location, ct);

        if (updated is null)
        {
            _logger.LogInformation(
                "Location {LocationId} update not found or archived by actor {ActorId}; correlation {CorrelationId}",
                id,
                actorId,
                HttpContext.TraceIdentifier);
            return NotFound();
        }

        _logger.LogInformation(
            "Location {LocationId} updated by actor {ActorId}; correlation {CorrelationId}",
            id,
            actorId,
            HttpContext.TraceIdentifier);

        return Ok(ToResponse(updated));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        if (!TryGetActorId(out var actorId))
            return Unauthorized();

        var result = await _repository.ArchiveAsync(id, actorId, DateTime.UtcNow, ct);
        if (result == LocationArchiveResult.NotFound)
        {
            _logger.LogInformation(
                "Location {LocationId} archive not found for actor {ActorId}; correlation {CorrelationId}",
                id,
                actorId,
                HttpContext.TraceIdentifier);
            return NotFound();
        }

        _logger.LogInformation(
            "Location {LocationId} archive result {ArchiveResult} by actor {ActorId}; correlation {CorrelationId}",
            id,
            result,
            actorId,
            HttpContext.TraceIdentifier);
        return NoContent();
    }

    private bool TryGetActorId(out string actorId)
    {
        actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(actorId);
    }

    private static GeoJsonPoint<GeoJson2DGeographicCoordinates> CreatePoint(
        double latitude,
        double longitude)
    {
        return new GeoJsonPoint<GeoJson2DGeographicCoordinates>(
            new GeoJson2DGeographicCoordinates(longitude, latitude));
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static LocationResponse ToResponse(Location location)
    {
        return new LocationResponse
        {
            Id = location.Id,
            Title = location.Title,
            Description = location.Description,
            Category = location.Category,
            Address = location.Address,
            Latitude = location.LocationPoint.Coordinates.Latitude,
            Longitude = location.LocationPoint.Coordinates.Longitude,
            CreatedAtUtc = location.CreatedAtUtc,
            UpdatedAtUtc = location.UpdatedAtUtc
        };
    }
}
