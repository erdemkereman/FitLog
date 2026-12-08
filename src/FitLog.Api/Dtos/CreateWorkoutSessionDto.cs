using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos;

public class CreateWorkoutSessionDto
{
    [Range(1, int.MaxValue)]
    public int WorkoutId { get; set; }
}