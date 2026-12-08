namespace FitLog.Api.Dtos;

public class PreviousExercisePerformanceDto
{
    public string ExerciseName { get; set; } = string.Empty;
    public DateTime LastWorkoutDate { get; set; }

    public ICollection<SessionSetDetailDto> SessionSetDetails { get; set; }
        = new List<SessionSetDetailDto>();
}