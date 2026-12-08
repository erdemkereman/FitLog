using FitLog.Api.Data;
using FitLog.Api.Entities;
using FitLog.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FitLog.Api.Repositories;

public class WorkoutRepository : IWorkoutRepository
{
    private readonly FitLogDbContext _context;

    public WorkoutRepository(FitLogDbContext context)
    {
        _context = context;
    }

    public Task WorkoutCreateAsync(Workout workout)
    {
        _context.Workouts.Add(workout);
        return _context.SaveChangesAsync();
    }

    public async Task<List<Workout>> GetAllWorkoutsAsync(int userId)
    {
        return await _context.Workouts
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .ToListAsync();
    }

    public async Task<Workout?> GetWorkoutByIdAsync(
        int id,
        int userId)
    {
        return await _context.Workouts
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.UserId == userId);
    }

    public Task UpdateWorkoutAsync(Workout workout)
    {
        _context.Workouts.Update(workout);
        return _context.SaveChangesAsync();
    }

    public Task DeleteWorkoutAsync(Workout workout)
    {
        _context.Workouts.Remove(workout);
        return _context.SaveChangesAsync();
    }

    public Task AddWorkoutExerciseAsync(WorkoutExercise workoutExercise)
    {
        _context.WorkoutExercises.Add(workoutExercise);
        return _context.SaveChangesAsync();
    }

    public async Task<bool> WorkoutExerciseExistsAsync(
        int workoutId,
        int exerciseId)
    {
        return await _context.WorkoutExercises.AnyAsync(x =>
            x.WorkoutId == workoutId &&
            x.ExerciseId == exerciseId);
    }

    public async Task<List<WorkoutExercise>> GetWorkoutExercisesAsync(
        int workoutId)
    {
        return await _context.WorkoutExercises
            .AsNoTracking()
            .Where(x => x.WorkoutId == workoutId)
            .Include(x => x.Exercise)
            .ToListAsync();
    }

    public Task UpdateWorkoutExerciseAsync(WorkoutExercise workoutExercise)
    {
        _context.WorkoutExercises.Update(workoutExercise);
        return _context.SaveChangesAsync();
    }

    public async Task<WorkoutExercise?> GetWorkoutExerciseAsync(
        int workoutId,
        int exerciseId,
        int userId)
    {
        return await _context.WorkoutExercises
            .FirstOrDefaultAsync(x =>
                x.WorkoutId == workoutId &&
                x.ExerciseId == exerciseId &&
                x.Workout.UserId == userId);
    }

    public Task DeleteWorkoutExerciseAsync(WorkoutExercise workoutExercise)
    {
        _context.WorkoutExercises.Remove(workoutExercise);
        return _context.SaveChangesAsync();
    }

    public Task AddWorkoutSetAsync(WorkoutSet workoutSet)
    {
        _context.WorkoutSets.Add(workoutSet);
        return _context.SaveChangesAsync();
    }

    public async Task<bool> WorkoutSetExistsAsync(
        int workoutExerciseId,
        int setNumber)
    {
        return await _context.WorkoutSets.AnyAsync(x =>
            x.WorkoutExerciseId == workoutExerciseId &&
            x.SetNumber == setNumber);
    }

    public async Task<List<WorkoutSet>> GetWorkoutSetsAsync(
        int workoutExerciseId)
    {
        return await _context.WorkoutSets
            .AsNoTracking()
            .Where(x => x.WorkoutExerciseId == workoutExerciseId)
            .OrderBy(x => x.SetNumber)
            .ToListAsync();
    }

    public async Task<WorkoutSet?> GetWorkoutSetAsync(
        int workoutId,
        int exerciseId,
        int workoutSetId,
        int userId)
    {
        return await _context.WorkoutSets
            .FirstOrDefaultAsync(x =>
                x.Id == workoutSetId &&
                x.WorkoutExercise.WorkoutId == workoutId &&
                x.WorkoutExercise.ExerciseId == exerciseId &&
                x.WorkoutExercise.Workout.UserId == userId);
    }

    public Task UpdateWorkoutSetAsync(WorkoutSet workoutSet)
    {
        _context.WorkoutSets.Update(workoutSet);
        return _context.SaveChangesAsync();
    }

    public async Task<bool> WorkoutSetExistsForUpdateAsync(
        int workoutExerciseId,
        int setNumber,
        int workoutSetId)
    {
        return await _context.WorkoutSets.AnyAsync(x =>
            x.WorkoutExerciseId == workoutExerciseId &&
            x.SetNumber == setNumber &&
            x.Id != workoutSetId);
    }

    public Task DeleteWorkoutSetAsync(WorkoutSet workoutSet)
    {
        _context.WorkoutSets.Remove(workoutSet);
        return _context.SaveChangesAsync();
    }

    public async Task<Workout?> GetWorkoutWithExercisesAsync(
        int workoutId,
        int userId)
    {
        return await _context.Workouts
            .Include(w => w.WorkoutExercises)
            .FirstOrDefaultAsync(w =>
                w.Id == workoutId &&
                w.UserId == userId);
    }
}
