using System.ComponentModel.DataAnnotations;

namespace DemoSite.Contracts.Locations;

public sealed class LocationUpsertRequest : IValidatableObject
{
    [Required, StringLength(120, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(2000, MinimumLength = 1)]
    public string Description { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Category { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    [Required, Range(-90, 90)]
    public double? Latitude { get; set; }

    [Required, Range(-180, 180)]
    public double? Longitude { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Latitude.HasValue && !double.IsFinite(Latitude.Value))
        {
            yield return new ValidationResult(
                "Latitude must be a finite number.",
                new[] { nameof(Latitude) });
        }

        if (Longitude.HasValue && !double.IsFinite(Longitude.Value))
        {
            yield return new ValidationResult(
                "Longitude must be a finite number.",
                new[] { nameof(Longitude) });
        }
    }
}
