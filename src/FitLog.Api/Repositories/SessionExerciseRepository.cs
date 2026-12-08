using FitLog.Api.Data;
using FitLog.Api.Entities;
using FitLog.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FitLog.Api.Repositories;

public class SessionExerciseRepository : ISessionExerciseRepository
{
    private readonly FitLogDbContext _context;

    public SessionExerciseRepository(FitLogDbContext context)
    {
        _context = context;
    }

    public Task<bool> ExistsAsync(int sessionId, int exerciseId)
    {
        return _context.SessionExercises.AnyAsync(x =>
            x.WorkoutSessionId == sessionId &&
            x.ExerciseId == exerciseId);
    }

    public Task AddAsync(SessionExercise sessionExercise)
    {
        _context.SessionExercises.Add(sessionExercise);
        return _context.SaveChangesAsync();
    }
}