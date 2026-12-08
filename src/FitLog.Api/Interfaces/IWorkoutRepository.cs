using FitLog.Api.Entities;

namespace FitLog.Api.Interfaces;

public interface IWorkoutRepository
{
    Task WorkoutCreateAsync(Workout workout);

    Task<List<Workout>> GetAllWorkoutsAsync(int userId);

    Task<Workout?> GetWorkoutByIdAsync(int id, int userId);

    Task UpdateWorkoutAsync(Workout workout);

    Task DeleteWorkoutAsync(Workout workout);

    Task AddWorkoutExerciseAsync(WorkoutExercise workoutExercise);

    Task<bool> WorkoutExerciseExistsAsync(int workoutId, int exerciseId);

    Task<List<WorkoutExercise>> GetWorkoutExercisesAsync(int workoutId);

    Task UpdateWorkoutExerciseAsync(WorkoutExercise workoutExercise);

    Task<WorkoutExercise?> GetWorkoutExerciseAsync(
        int workoutId,
        int exerciseId,
        int userId);

    Task DeleteWorkoutExerciseAsync(WorkoutExercise workoutExercise);

    Task AddWorkoutSetAsync(WorkoutSet workoutSet);

    Task<bool> WorkoutSetExistsAsync(
        int workoutExerciseId,
        int setNumber);

    Task<List<WorkoutSet>> GetWorkoutSetsAsync(int workoutExerciseId);

    Task<WorkoutSet?> GetWorkoutSetAsync(
        int workoutId,
        int exerciseId,
        int workoutSetId,
        int userId);

    Task UpdateWorkoutSetAsync(WorkoutSet workoutSet);

    Task<bool> WorkoutSetExistsForUpdateAsync(
        int workoutExerciseId,
        int setNumber,
        int workoutSetId);

    Task DeleteWorkoutSetAsync(WorkoutSet workoutSet);

    Task<Workout?> GetWorkoutWithExercisesAsync(
        int workoutId, int userId);
}