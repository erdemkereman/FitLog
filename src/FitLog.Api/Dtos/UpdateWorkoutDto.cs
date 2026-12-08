using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos;

public class UpdateWorkoutDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime WorkoutDate { get; set; }
}