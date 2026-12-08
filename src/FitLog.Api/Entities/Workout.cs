namespace FitLog.Api.Entities;

public class Workout
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime WorkoutDate { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<WorkoutExercise> WorkoutExercises { get; set; }
        = new List<WorkoutExercise>();

    public ICollection<WorkoutSession> WorkoutSession { get; set; }
        = new List<WorkoutSession>();
}