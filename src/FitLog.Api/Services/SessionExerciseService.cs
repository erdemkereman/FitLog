using FitLog.Api.Data;
using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enum;
using FitLog.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FitLog.Api.Services;

public class SessionExerciseService : ISessionExerciseService
{
    private readonly FitLogDbContext _context;
    private readonly ISessionExerciseRepository _sessionExerciseRepository;
    private readonly ICurrentUserService _currentUser;

    public SessionExerciseService(
        FitLogDbContext context,
        ISessionExerciseRepository sessionExerciseRepository,
        ICurrentUserService currentUser)
    {
        _context = context;
        _sessionExerciseRepository = sessionExerciseRepository;
        _currentUser = currentUser;
    }

    public async Task<AddSessionExerciseResult> AddSessionExerciseAsync(
        int sessionId,
        CreateSessionExerciseDto dto)
    {
        int? currentUserId = _currentUser.UserId;

        if (currentUserId is null)
        {
            throw new UnauthorizedAccessException("User not logged in");
        }

        var session = await _context.WorkoutSessions
            .FirstOrDefaultAsync(x =>
                x.Id == sessionId &&
                x.Workout.UserId == currentUserId.Value);

        if (session == null)
            return AddSessionExerciseResult.SessionNotFound;

        if (session.CompletedAt != null)
            return AddSessionExerciseResult.SessionAlreadyCompleted;

        bool exerciseExists = await _context.Exercises
            .AnyAsync(x => x.Id == dto.ExerciseId);

        if (!exerciseExists)
            return AddSessionExerciseResult.ExerciseNotFound;

        bool alreadyExists = await _sessionExerciseRepository
            .ExistsAsync(sessionId, dto.ExerciseId);

        if (alreadyExists)
            return AddSessionExerciseResult.AlreadyExists;

        SessionExercise sessionExercise = new SessionExercise
        {
            WorkoutSessionId = sessionId,
            ExerciseId = dto.ExerciseId
        };

        await _sessionExerciseRepository.AddAsync(sessionExercise);

        return AddSessionExerciseResult.Success;
    }
}