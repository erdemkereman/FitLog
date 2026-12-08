using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enum;
using FitLog.Api.Interfaces;
using FitLog.Api.Services;
using Moq;

namespace FitLog.UnitTests.Services;

[TestClass]
public class SessionExerciseServiceTests
{
    private Mock<ISessionExerciseRepository> _repository = null!;
    private Mock<ICurrentUserService> _userService = null!;
    private Mock<IExerciseRepository> _exerciseRepository = null!;
    private Mock<IWorkoutSessionRepository> _workoutSessionRepository = null!;
    private SessionExerciseService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _repository = new Mock<ISessionExerciseRepository>();
        _userService = new Mock<ICurrentUserService>();
        _exerciseRepository = new Mock<IExerciseRepository>();
        _workoutSessionRepository = new Mock<IWorkoutSessionRepository>();

        _userService.Setup(x => x.UserId).Returns(2);

        _service = new SessionExerciseService(
            _repository.Object,
            _userService.Object,
            _exerciseRepository.Object,
            _workoutSessionRepository.Object
        );
    }

    private void SetupSession(
        bool completed = false,
        bool exerciseExists = true)
    {
        var workout = new Workout
        {
            Id = 1,
            UserId = 2,
            Name = "Push Day",
            Description = "Chest and Triceps"
        };

        var session = new WorkoutSession
        {
            Id = 1,
            WorkoutId = 1,
            Workout = workout,
            StartedAt = DateTime.UtcNow.AddMinutes(-30),
            CompletedAt = completed ? DateTime.UtcNow : null
        };

        _workoutSessionRepository
            .Setup(x => x.GetWorkoutSessionByIdAsync(1, 2))
            .ReturnsAsync(session);

        if (exerciseExists)
        {
            var exercise = new Exercise
            {
                Id = 5,
                Name = "Bench Press",
                EquipmentType = "Barbell",
                ExerciseType = "Strength",
                MuscleGroup = "Chest"
            };

            _exerciseRepository
                .Setup(x => x.GetExerciseAsync(5))
                .ReturnsAsync(exercise);
        }
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_ValidData_ShouldAddExercise()
    {
        SetupSession();

        var dto = new CreateSessionExerciseDto
        {
            ExerciseId = 5
        };

        _repository.Setup(x => x.ExistsAsync(1, 5))
            .ReturnsAsync(false);

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(AddSessionExerciseResult.Success, result);

        _workoutSessionRepository.Verify(
            x => x.GetWorkoutSessionByIdAsync(1, 2),
            Times.Once());

        _exerciseRepository.Verify(
            x => x.GetExerciseAsync(5),
            Times.Once());

        _repository.Verify(
            x => x.AddAsync(It.Is<SessionExercise>(e =>
                e.WorkoutSessionId == 1 &&
                e.ExerciseId == 5)),
            Times.Once());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_SessionNotFound_ShouldNotAdd()
    {
        var dto = new CreateSessionExerciseDto
        {
            ExerciseId = 5
        };

        _workoutSessionRepository
            .Setup(x => x.GetWorkoutSessionByIdAsync(999, 2))
            .ReturnsAsync((WorkoutSession?)null);

        var result = await _service.AddSessionExerciseAsync(999, dto);

        Assert.AreEqual(
            AddSessionExerciseResult.SessionNotFound, result);

        _workoutSessionRepository.Verify(
            x => x.GetWorkoutSessionByIdAsync(999, 2),
            Times.Once());

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_OtherUsersSession_ShouldNotAdd()
    {
        var dto = new CreateSessionExerciseDto
        {
            ExerciseId = 5
        };

        _workoutSessionRepository
            .Setup(x => x.GetWorkoutSessionByIdAsync(1, 2))
            .ReturnsAsync((WorkoutSession?)null);

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(
            AddSessionExerciseResult.SessionNotFound, result);

        _workoutSessionRepository.Verify(
            x => x.GetWorkoutSessionByIdAsync(1, 2),
            Times.Once());

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_CompletedSession_ShouldNotAdd()
    {
        SetupSession(completed: true);

        var dto = new CreateSessionExerciseDto
        {
            ExerciseId = 5
        };

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(
            AddSessionExerciseResult.SessionAlreadyCompleted,
            result);

        _exerciseRepository.Verify(
            x => x.GetExerciseAsync(It.IsAny<int>()),
            Times.Never());

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_ExerciseNotFound_ShouldNotAdd()
    {
        SetupSession(exerciseExists: false);

        var dto = new CreateSessionExerciseDto
        {
            ExerciseId = 999
        };

        _exerciseRepository
            .Setup(x => x.GetExerciseAsync(999))
            .ReturnsAsync((Exercise?)null);

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(
            AddSessionExerciseResult.ExerciseNotFound,
            result);

        _exerciseRepository.Verify(
            x => x.GetExerciseAsync(999),
            Times.Once());

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_AlreadyExists_ShouldNotAdd()
    {
        SetupSession();

        var dto = new CreateSessionExerciseDto
        {
            ExerciseId = 5
        };

        _repository.Setup(x => x.ExistsAsync(1, 5))
            .ReturnsAsync(true);

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(
            AddSessionExerciseResult.AlreadyExists,
            result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_UnauthenticatedUser_ShouldThrow()
    {
        _userService.Setup(x => x.UserId)
            .Returns((int?)null);

        var dto = new CreateSessionExerciseDto
        {
            ExerciseId = 5
        };

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.AddSessionExerciseAsync(1, dto));

        _workoutSessionRepository.Verify(
            x => x.GetWorkoutSessionByIdAsync(
                It.IsAny<int>(), It.IsAny<int>()),
            Times.Never());

        _exerciseRepository.Verify(
            x => x.GetExerciseAsync(It.IsAny<int>()),
            Times.Never());

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }
}