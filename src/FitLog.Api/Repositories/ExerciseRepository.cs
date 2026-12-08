using FitLog.Api.Data;
using FitLog.Api.Entities;
using FitLog.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FitLog.Api.Repositories;

public class ExerciseRepository : IExerciseRepository
{
    private readonly FitLogDbContext _context;

    public ExerciseRepository(FitLogDbContext context)
    {
        _context = context;
    }

    public Task CreateExerciseAsync(Exercise exercise)
    {
        _context.Exercises.Add(exercise);
        return _context.SaveChangesAsync();
    }

    public Task<List<Exercise>> GetAllExercisesAsync()
    {
        return _context.Exercises
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<Exercise?> GetExerciseAsync(int id)
    {
        return await _context.Exercises.FindAsync(id);
    }

    public Task UpdateExerciseAsync(Exercise exercise)
    {
        _context.Exercises.Update(exercise);
        return _context.SaveChangesAsync();
    }

    public Task DeleteExerciseAsync(Exercise exercise)
    {
        _context.Exercises.Remove(exercise);
        return _context.SaveChangesAsync();
    }
}