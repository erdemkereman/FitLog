
using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enum;
using FitLog.Api.Enums;
using FitLog.Api.Interfaces;
using WorkoutSession = FitLog.Api.Entities.WorkoutSession;

namespace FitLog.Api.Services;

public class WorkoutSessionService : IWorkoutSessionService
{
    private readonly IWorkoutSessionRepository _workoutSessionRepository;
    private readonly IWorkoutRepository _workoutRepository;
    private readonly ICurrentUserService _currentUserService;

    public WorkoutSessionService(
        IWorkoutSessionRepository workoutSessionRepository,
        IWorkoutRepository workoutRepository,
        ICurrentUserService currentUserService)
    {
        _workoutSessionRepository = workoutSessionRepository;
        _workoutRepository = workoutRepository;
        _currentUserService = currentUserService;
    }

    public async Task<CreateWorkoutSessionResponse> CreateWorkoutSessionAsync(
        CreateWorkoutSessionDto createWorkoutSessionDto)
    {
        int userId = GetCurrentId();

        Workout? workout = await _workoutRepository
            .GetWorkoutWithExercisesAsync(
                createWorkoutSessionDto.WorkoutId, userId);

        if (workout is null)
        {
            return new CreateWorkoutSessionResponse
            {
                Result = CreateWorkoutSessionResult.WorkoutNotFound,
                Session = null
            };
        }

        WorkoutSession workoutSession = new WorkoutSession
        {
            WorkoutId = workout.Id,
            StartedAt = DateTime.UtcNow,
            CompletedAt = null,

            SessionExercises = workout.WorkoutExercises
                .Select(workoutExercise => new SessionExercise
                {
                    ExerciseId = workoutExercise.ExerciseId
                })
                .ToList()
        };

        await _workoutSessionRepository
            .CreateWorkoutSessionAsync(workoutSession);

        WorkoutSessionDto responseDto = new WorkoutSessionDto
        {
            Id = workoutSession.Id,
            WorkoutId = workoutSession.WorkoutId,
            WorkoutName = workout.Name,
            StartedAt = workoutSession.StartedAt,
            CompletedAt = workoutSession.CompletedAt
        };

        return new CreateWorkoutSessionResponse
        {
            Result = CreateWorkoutSessionResult.Success,
            Session = responseDto
        };
    }

    public async Task<CompleteWorkoutSessionResult> CompleteWorkoutSessionAsync(
        int id)
    {
        int userId = GetCurrentId();

        WorkoutSession? workoutSession =
            await _workoutSessionRepository
                .GetWorkoutSessionByIdAsync(id, userId);

        if (workoutSession is null)
        {
            return CompleteWorkoutSessionResult.NotFound;
        }

        if (workoutSession.CompletedAt == null)
        {
            workoutSession.CompletedAt = DateTime.UtcNow;
        }
        else
        {
            return CompleteWorkoutSessionResult.AlreadyCompleted;
        }

        await _workoutSessionRepository
            .UpdateWorkoutSessionAsync(workoutSession);

        return CompleteWorkoutSessionResult.Success;
    }

    public async Task<List<WorkoutSessionHistoryDto>> GetWorkoutSessionHistoryAsync()
    {
        int userId = GetCurrentId();

        List<WorkoutSession> workoutSessions =
            await _workoutSessionRepository
                .GetWorkoutSessionHistoryAsync(userId);

        var history = workoutSessions
            .Where(x => x.CompletedAt.HasValue)
            .Select(x => new WorkoutSessionHistoryDto
            {
                Id = x.Id,
                StartedAt = x.StartedAt,
                CompletedAt = x.CompletedAt,
                WorkoutName = x.Workout.Name,
                DurationMinutes =
                    (x.CompletedAt!.Value - x.StartedAt).TotalMinutes
            }).ToList();

        return history;
    }

    public async Task<List<WorkoutSessionHistoryDto>> GetActiveWorkoutSessionsAsync()
    {
        int userId = GetCurrentId();
        var sessions = await _workoutSessionRepository.GetActiveWorkoutSessionsAsync(userId);
        return sessions.Select(x => new WorkoutSessionHistoryDto
        {
            Id = x.Id,
            WorkoutName = x.Workout.Name,
            StartedAt = x.StartedAt,
            CompletedAt = null,
            DurationMinutes = null
        }).ToList();
    }

    public async Task<WorkoutSessionDetailDto?> GetWorkoutSessionDetailAsync(
        int id)
    {
        int userId = GetCurrentId();

        WorkoutSession? workoutSession =
            await _workoutSessionRepository
                .GetWorkoutSessionDetailAsync(id, userId);

        if (workoutSession is null)
        {
            return null;
        }

        var detail = new WorkoutSessionDetailDto
        {
            Id = workoutSession.Id,
            WorkoutName = workoutSession.Workout.Name,
            StartedAt = workoutSession.StartedAt,
            CompletedAt = workoutSession.CompletedAt,

            DurationMinutes = workoutSession.CompletedAt.HasValue
                ? Math.Round(
                    (workoutSession.CompletedAt.Value -
                     workoutSession.StartedAt).TotalMinutes, 1)
                : null,

            Exercises = workoutSession.SessionExercises
                .OrderBy(x => x.Id)
                .Select(x => new SessionExerciseDetailDto
                {
                    Id = x.Id,
                    ExerciseId = x.ExerciseId,
                    ExerciseName = x.Exercise.Name,

                    Sets = x.SessionSets
                        .OrderBy(s => s.SetNumber)
                        .Select(s => new SessionSetDetailDto
                        {
                            Id = s.Id,
                            SetNumber = s.SetNumber,
                            Weight = s.Weight,
                            RepetitionCount = s.RepetitionCount
                        })
                        .ToList()
                })
                .ToList()
        };

        return detail;
    }

    public async Task<PreviousExercisePerformanceDto?> GetPreviousExercisePerformanceAsync(
        int exerciseId)
    {
        int userId = GetCurrentId();

        var sessionExercise = await _workoutSessionRepository
            .GetPreviousExercisePerformanceAsync(exerciseId, userId);

        if (sessionExercise is null ||
            sessionExercise.WorkoutSession.CompletedAt is not DateTime completedAt)
        {
            return null;
        }

        var result = new PreviousExercisePerformanceDto
        {
            ExerciseName = sessionExercise.Exercise.Name,
            LastWorkoutDate = completedAt,

            SessionSetDetails = sessionExercise.SessionSets
                .Select(x => new SessionSetDetailDto
                {
                    Id = x.Id,
                    SetNumber = x.SetNumber,
                    Weight = x.Weight,
                    RepetitionCount = x.RepetitionCount
                })
                .OrderBy(x => x.SetNumber)
                .ToList()
        };

        return result;
    }

    private int GetCurrentId()
    {
        int? userId = _currentUserService.UserId;

        if (userId is null)
        {
            throw new UnauthorizedAccessException("User not logged in");
        }

        return userId.Value;
    }
}
