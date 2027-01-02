using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos;

public class WorkoutDto : IValidatableObject
{
    // Populated from the persisted entity; incoming IDs are never used for creation.
    public int Id { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Description { get; set; } = string.Empty;

    public DateTime WorkoutDate { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (WorkoutDate == default)
        {
            yield return new ValidationResult(
                "Workout date is required.",
                new[] { nameof(WorkoutDate) });
        }
    }
}