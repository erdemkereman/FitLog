using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos;

public class CreateExerciseDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string MuscleGroup { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ExerciseType { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string EquipmentType { get; set; } = string.Empty;

    public string? TutorialUrl { get; set; }
}