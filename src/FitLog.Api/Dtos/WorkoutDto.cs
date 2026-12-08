namespace FitLog.Api.Dtos;

public class WorkoutDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime WorkoutDate { get; set; }
}