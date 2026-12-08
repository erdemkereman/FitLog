using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos;

public class AddExerciseToWorkoutDto
{
    [Range(1, int.MaxValue)]
    public int ExerciseId { get; set; }

    [Range(0, 2000)]
    public double Weight { get; set; }

    [Range(1, 1000)]
    public int RepetitionCount { get; set; }

    [Range(1, 100)]
    public int SetCount { get; set; }
}