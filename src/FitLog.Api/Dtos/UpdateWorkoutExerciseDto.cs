using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos;

public class UpdateWorkoutExerciseDto
{
    [Range(0, 2000)]
    public double Weight { get; set; }

    [Range(1, 1000)]
    public int RepetitionCount { get; set; }

    [Range(1, 100)]
    public int SetCount { get; set; }
}