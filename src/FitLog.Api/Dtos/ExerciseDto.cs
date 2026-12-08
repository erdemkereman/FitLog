namespace FitLog.Api.Dtos;

public class ExerciseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string MuscleGroup { get; set; } = string.Empty;
    public string ExerciseType { get; set; } = string.Empty;
    public string EquipmentType { get; set; } = string.Empty;
    public string? TutorialUrl { get; set; }
}