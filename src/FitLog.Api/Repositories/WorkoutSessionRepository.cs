
using FitLog.Api.Data;
using FitLog.Api.Entities;
using FitLog.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FitLog.Api.Repositories;

public class WorkoutSessionRepository : IWorkoutSessionRepository
{
    private readonly FitLogDbContext _context;

    public WorkoutSessionRepository(FitLogDbContext context)
    {
        _context = context;
    }

    public Task CreateWorkoutSessionAsync(WorkoutSession workoutSession)
    {
        _context.WorkoutSessions.Add(workoutSession);
        return _context.SaveChangesAsync();
    }

    public Task<WorkoutSession?> GetWorkoutSessionByIdAsync(
        int id, int userId)
    {
        return _context.WorkoutSessions
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.Workout.UserId == userId);
    }

    public Task UpdateWorkoutSessionAsync(WorkoutSession workoutSession)
    {
        _context.WorkoutSessions.Update(workoutSession);
        return _context.SaveChangesAsync();
    }

    public Task<List<WorkoutSession>> GetWorkoutSessionHistoryAsync(
        int userId)
    {
        return _context.WorkoutSessions
            .Include(x => x.Workout)
            .Where(x =>
                x.CompletedAt != null &&
                x.Workout.UserId == userId)
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync();
    }

    public Task<WorkoutSession?> GetWorkoutSessionDetailAsync(
        int id, int userId)
    {
        Task<WorkoutSession?> workoutSession = _context.WorkoutSessions
            .Include(x => x.Workout)
            .Include(x => x.SessionExercises)
                .ThenInclude(x => x.Exercise)
            .Include(x => x.SessionExercises)
                .ThenInclude(x => x.SessionSets)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.Workout.UserId == userId);

        return workoutSession;
    }

    public Task<SessionExercise?> GetPreviousExercisePerformanceAsync(
        int exerciseId, int userId)
    {
        Task<SessionExercise?> sessionExercise = _context.SessionExercises
            .Include(x => x.Exercise)
            .Include(x => x.SessionSets)
            .Include(x => x.WorkoutSession)
            .Where(x =>
                x.ExerciseId == exerciseId &&
                x.WorkoutSession.CompletedAt != null &&
                x.WorkoutSession.Workout.UserId == userId)
            .OrderByDescending(x => x.WorkoutSession.CompletedAt)
            .FirstOrDefaultAsync();

        return sessionExercise;
    }
}
