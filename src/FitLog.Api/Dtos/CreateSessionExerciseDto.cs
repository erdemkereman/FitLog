using System.ComponentModel.DataAnnotations;

namespace FitLog.Api.Dtos;

public class CreateSessionExerciseDto
{
    [Range(1, int.MaxValue)]
    public int ExerciseId { get; set; }
}