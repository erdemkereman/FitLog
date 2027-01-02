using FitLog.Api.Entities;

namespace FitLog.Api.Interfaces;

public interface IWorkoutSessionRepository
{
    Task CreateWorkoutSessionAsync(
        WorkoutSession workoutSession);

    Task<WorkoutSession?> GetWorkoutSessionByIdAsync(
        int id, int userId);

    Task UpdateWorkoutSessionAsync(
        WorkoutSession workoutSession);

    Task<List<WorkoutSession>> GetWorkoutSessionHistoryAsync(
        int userId);

    Task<List<WorkoutSession>> GetActiveWorkoutSessionsAsync(int userId);

    Task<WorkoutSession?> GetWorkoutSessionDetailAsync(
        int id, int userId);

    Task<SessionExercise?> GetPreviousExercisePerformanceAsync(
        int exerciseId, int userId);
}