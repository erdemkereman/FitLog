using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enum;
using FitLog.Api.Interfaces;


namespace FitLog.Api.Services;

public class SessionExerciseService : ISessionExerciseService
{
    private readonly IExerciseRepository _exerciseRepository;
    private readonly IWorkoutSessionRepository _workoutSessionRepository;
    private readonly ISessionExerciseRepository _sessionExerciseRepository;
    private readonly ICurrentUserService _currentUser;

    public SessionExerciseService(
        ISessionExerciseRepository sessionExerciseRepository,
        ICurrentUserService currentUser,
        IExerciseRepository exerciseRepository,
        IWorkoutSessionRepository workoutSessionRepository)
    {
        _sessionExerciseRepository = sessionExerciseRepository;
        _currentUser = currentUser;
        _exerciseRepository = exerciseRepository;
        _workoutSessionRepository = workoutSessionRepository;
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

        var session = await _workoutSessionRepository
            .GetWorkoutSessionByIdAsync(sessionId, currentUserId.Value);

        if (session == null)
            return AddSessionExerciseResult.SessionNotFound;

        if (session.CompletedAt != null)
            return AddSessionExerciseResult.SessionAlreadyCompleted;

        var exercise = await _exerciseRepository
            .GetExerciseAsync(dto.ExerciseId);

        if (exercise == null)
        {
            return AddSessionExerciseResult.ExerciseNotFound;
        }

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