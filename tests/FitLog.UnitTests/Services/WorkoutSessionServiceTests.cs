
using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enum;
using FitLog.Api.Enums;
using FitLog.Api.Interfaces;
using FitLog.Api.Services;
using Moq;

namespace FitLog.UnitTests.Services;

[TestClass]
public class WorkoutSessionServiceTests
{
    private Mock<IWorkoutSessionRepository> _sessionRepository = null!;
    private Mock<IWorkoutRepository> _workoutRepository = null!;
    private Mock<ICurrentUserService> _userService = null!;
    private WorkoutSessionService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _sessionRepository = new Mock<IWorkoutSessionRepository>();
        _workoutRepository = new Mock<IWorkoutRepository>();
        _userService = new Mock<ICurrentUserService>();

        _userService.Setup(x => x.UserId).Returns(2);

        _service = new WorkoutSessionService(
            _sessionRepository.Object,
            _workoutRepository.Object,
            _userService.Object
        );
    }

    [TestMethod]
    public async Task CreateWorkoutSessionAsync_ValidWorkout_ShouldCreateSession()
    {
        var workout = new Workout
        {
            Id = 1,
            UserId = 2,
            Name = "Push Day",
            WorkoutExercises = new List<WorkoutExercise>
            {
                new WorkoutExercise { ExerciseId = 5 },
                new WorkoutExercise { ExerciseId = 6 }
            }
        };

        var dto = new CreateWorkoutSessionDto { WorkoutId = 1 };

        _workoutRepository
            .Setup(x => x.GetWorkoutWithExercisesAsync(1, 2))
            .ReturnsAsync(workout);

        var result = await _service.CreateWorkoutSessionAsync(dto);

        Assert.AreEqual(CreateWorkoutSessionResult.Success, result.Result);
        Assert.IsNotNull(result.Session);
        Assert.AreEqual(1, result.Session.WorkoutId);
        Assert.AreEqual(workout.Name, result.Session.WorkoutName);
        Assert.IsNull(result.Session.CompletedAt);

        _sessionRepository.Verify(
            x => x.CreateWorkoutSessionAsync(
                It.Is<WorkoutSession>(s =>
                    s.WorkoutId == 1 &&
                    s.CompletedAt == null &&
                    s.SessionExercises.Count == 2 &&
                    s.SessionExercises.Any(e => e.ExerciseId == 5) &&
                    s.SessionExercises.Any(e => e.ExerciseId == 6))),
            Times.Once());

        _workoutRepository.Verify(
            x => x.GetWorkoutWithExercisesAsync(1, 2),
            Times.Once());
    }

    [TestMethod]
    public async Task CreateWorkoutSessionAsync_WorkoutNotFound_ShouldNotCreate()
    {
        _workoutRepository
            .Setup(x => x.GetWorkoutWithExercisesAsync(999, 2))
            .ReturnsAsync((Workout?)null);

        var result = await _service.CreateWorkoutSessionAsync(
            new CreateWorkoutSessionDto { WorkoutId = 999 });

        Assert.AreEqual(
            CreateWorkoutSessionResult.WorkoutNotFound,
            result.Result);

        Assert.IsNull(result.Session);

        _sessionRepository.Verify(
            x => x.CreateWorkoutSessionAsync(It.IsAny<WorkoutSession>()),
            Times.Never());
    }

    [TestMethod]
    public async Task CreateWorkoutSessionAsync_UnauthenticatedUser_ShouldThrow()
    {
        _userService.Setup(x => x.UserId).Returns((int?)null);

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.CreateWorkoutSessionAsync(
                new CreateWorkoutSessionDto { WorkoutId = 1 }));

        _sessionRepository.Verify(
            x => x.CreateWorkoutSessionAsync(It.IsAny<WorkoutSession>()),
            Times.Never());

        _workoutRepository.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CompleteWorkoutSessionAsync_ActiveSession_ShouldComplete()
    {
        var session = new WorkoutSession
        {
            Id = 1,
            WorkoutId = 1,
            StartedAt = DateTime.UtcNow.AddMinutes(-45),
            CompletedAt = null
        };

        _sessionRepository
            .Setup(x => x.GetWorkoutSessionByIdAsync(1, 2))
            .ReturnsAsync(session);

        var result = await _service.CompleteWorkoutSessionAsync(1);

        Assert.AreEqual(CompleteWorkoutSessionResult.Success, result);
        Assert.IsNotNull(session.CompletedAt);
        Assert.IsTrue(session.CompletedAt >= session.StartedAt);

        _sessionRepository.Verify(
            x => x.UpdateWorkoutSessionAsync(session),
            Times.Once());
    }

    [TestMethod]
    public async Task CompleteWorkoutSessionAsync_NotFound_ShouldNotComplete()
    {
        _sessionRepository
            .Setup(x => x.GetWorkoutSessionByIdAsync(999, 2))
            .ReturnsAsync((WorkoutSession?)null);

        var result = await _service.CompleteWorkoutSessionAsync(999);

        Assert.AreEqual(CompleteWorkoutSessionResult.NotFound, result);

        _sessionRepository.Verify(
            x => x.UpdateWorkoutSessionAsync(It.IsAny<WorkoutSession>()),
            Times.Never());
    }

    [TestMethod]
    public async Task CompleteWorkoutSessionAsync_AlreadyCompleted_ShouldNotUpdate()
    {
        var completedAt = DateTime.UtcNow.AddHours(-1);

        var session = new WorkoutSession
        {
            Id = 1,
            StartedAt = completedAt.AddMinutes(-45),
            CompletedAt = completedAt
        };

        _sessionRepository
            .Setup(x => x.GetWorkoutSessionByIdAsync(1, 2))
            .ReturnsAsync(session);

        var result = await _service.CompleteWorkoutSessionAsync(1);

        Assert.AreEqual(
            CompleteWorkoutSessionResult.AlreadyCompleted, result);

        Assert.AreEqual(completedAt, session.CompletedAt);

        _sessionRepository.Verify(
            x => x.UpdateWorkoutSessionAsync(It.IsAny<WorkoutSession>()),
            Times.Never());
    }

    [TestMethod]
    public async Task GetWorkoutSessionHistoryAsync_ExistingSessions_ShouldReturnHistory()
    {
        var startedAt = new DateTime(2026, 12, 1, 10, 0, 0);

        var sessions = new List<WorkoutSession>
        {
            new WorkoutSession
            {
                Id = 1,
                WorkoutId = 1,
                Workout = new Workout { Name = "Push Day", UserId = 2 },
                StartedAt = startedAt,
                CompletedAt = startedAt.AddMinutes(60)
            }
        };

        _sessionRepository
            .Setup(x => x.GetWorkoutSessionHistoryAsync(2))
            .ReturnsAsync(sessions);

        var result = await _service.GetWorkoutSessionHistoryAsync();

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(1, result[0].Id);
        Assert.AreEqual("Push Day", result[0].WorkoutName);
        Assert.AreEqual(startedAt, result[0].StartedAt);
        Assert.AreEqual(sessions[0].CompletedAt, result[0].CompletedAt);
        Assert.AreEqual(60d, result[0].DurationMinutes);

        _sessionRepository.Verify(
            x => x.GetWorkoutSessionHistoryAsync(2),
            Times.Once());
    }

    [TestMethod]
    public async Task GetWorkoutSessionHistoryAsync_NoSessions_ShouldReturnEmptyList()
    {
        _sessionRepository
            .Setup(x => x.GetWorkoutSessionHistoryAsync(2))
            .ReturnsAsync(new List<WorkoutSession>());

        var result = await _service.GetWorkoutSessionHistoryAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetWorkoutSessionDetailAsync_ExistingSession_ShouldReturnDetail()
    {
        var startedAt = new DateTime(2026, 12, 1, 10, 0, 0);

        var session = new WorkoutSession
        {
            Id = 1,
            Workout = new Workout { Name = "Push Day", UserId = 2 },
            StartedAt = startedAt,
            CompletedAt = startedAt.AddMinutes(45),
            SessionExercises = new List<SessionExercise>
            {
                new SessionExercise
                {
                    Id = 1,
                    ExerciseId = 5,
                    Exercise = new Exercise
                    {
                        Id = 5,
                        Name = "Bench Press"
                    },
                    SessionSets = new List<SessionSet>
                    {
                        new SessionSet
                        {
                            Id = 2,
                            SetNumber = 2,
                            Weight = 65,
                            RepetitionCount = 8
                        },
                        new SessionSet
                        {
                            Id = 1,
                            SetNumber = 1,
                            Weight = 60,
                            RepetitionCount = 10
                        }
                    }
                }
            }
        };

        _sessionRepository
            .Setup(x => x.GetWorkoutSessionDetailAsync(1, 2))
            .ReturnsAsync(session);

        var result = await _service.GetWorkoutSessionDetailAsync(1);

        Assert.IsNotNull(result);
        Assert.AreEqual("Push Day", result.WorkoutName);
        Assert.AreEqual(45d, result.DurationMinutes);
        Assert.AreEqual(1, result.Exercises.Count);
        Assert.AreEqual("Bench Press", result.Exercises[0].ExerciseName);
        Assert.AreEqual(2, result.Exercises[0].Sets.Count);
        Assert.AreEqual(1, result.Exercises[0].Sets[0].SetNumber);
        Assert.AreEqual(2, result.Exercises[0].Sets[1].SetNumber);

        _sessionRepository.Verify(
            x => x.GetWorkoutSessionDetailAsync(1, 2),
            Times.Once());
    }

    [TestMethod]
    public async Task GetWorkoutSessionDetailAsync_NotFound_ShouldReturnNull()
    {
        _sessionRepository
            .Setup(x => x.GetWorkoutSessionDetailAsync(999, 2))
            .ReturnsAsync((WorkoutSession?)null);

        var result = await _service.GetWorkoutSessionDetailAsync(999);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task GetWorkoutSessionDetailAsync_ActiveSession_ShouldReturnNullDuration()
    {
        var session = new WorkoutSession
        {
            Id = 1,
            Workout = new Workout { Name = "Push Day", UserId = 2 },
            StartedAt = DateTime.UtcNow,
            CompletedAt = null,
            SessionExercises = new List<SessionExercise>()
        };

        _sessionRepository
            .Setup(x => x.GetWorkoutSessionDetailAsync(1, 2))
            .ReturnsAsync(session);

        var result = await _service.GetWorkoutSessionDetailAsync(1);

        Assert.IsNotNull(result);
        Assert.IsNull(result.CompletedAt);
        Assert.IsNull(result.DurationMinutes);
    }

    [TestMethod]
    public async Task GetPreviousExercisePerformanceAsync_ExistingPerformance_ShouldReturnData()
    {
        var completedAt = new DateTime(2026, 12, 1, 11, 0, 0);

        var sessionExercise = new SessionExercise
        {
            Id = 1,
            ExerciseId = 5,
            Exercise = new Exercise
            {
                Id = 5,
                Name = "Bench Press"
            },
            WorkoutSession = new WorkoutSession
            {
                CompletedAt = completedAt
            },
            SessionSets = new List<SessionSet>
            {
                new SessionSet
                {
                    Id = 2,
                    SetNumber = 2,
                    Weight = 65,
                    RepetitionCount = 8
                },
                new SessionSet
                {
                    Id = 1,
                    SetNumber = 1,
                    Weight = 60,
                    RepetitionCount = 10
                }
            }
        };

        _sessionRepository
            .Setup(x => x.GetPreviousExercisePerformanceAsync(5, 2))
            .ReturnsAsync(sessionExercise);

        var result = await _service.GetPreviousExercisePerformanceAsync(5);

        Assert.IsNotNull(result);
        Assert.AreEqual("Bench Press", result.ExerciseName);
        Assert.AreEqual(completedAt, result.LastWorkoutDate);
        Assert.AreEqual(2, result.SessionSetDetails.Count);
        Assert.AreEqual(1, result.SessionSetDetails.ElementAt(0).SetNumber);
        Assert.AreEqual(2, result.SessionSetDetails.ElementAt(1).SetNumber);

        _sessionRepository.Verify(
            x => x.GetPreviousExercisePerformanceAsync(5, 2),
            Times.Once());
    }

    [TestMethod]
    public async Task GetPreviousExercisePerformanceAsync_NoPerformance_ShouldReturnNull()
    {
        _sessionRepository
            .Setup(x => x.GetPreviousExercisePerformanceAsync(999, 2))
            .ReturnsAsync((SessionExercise?)null);

        var result = await _service.GetPreviousExercisePerformanceAsync(999);

        Assert.IsNull(result);
    }
}
