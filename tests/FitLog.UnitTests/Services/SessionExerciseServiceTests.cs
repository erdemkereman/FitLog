
using FitLog.Api.Data;
using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enum;
using FitLog.Api.Interfaces;
using FitLog.Api.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace FitLog.UnitTests.Services;

[TestClass]
public class SessionExerciseServiceTests
{
    private FitLogDbContext _context = null!;
    private Mock<ISessionExerciseRepository> _repository = null!;
    private Mock<ICurrentUserService> _userService = null!;
    private SessionExerciseService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<FitLogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new FitLogDbContext(options);

        _repository = new Mock<ISessionExerciseRepository>();
        _userService = new Mock<ICurrentUserService>();

        _userService.Setup(x => x.UserId).Returns(2);

        _service = new SessionExerciseService(
            _context,
            _repository.Object,
            _userService.Object
        );
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    private async Task SeedSessionAsync(
        int userId = 2,
        bool completed = false,
        bool exerciseExists = true)
    {
        var workout = new Workout
        {
            Id = 1,
            UserId = userId,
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

        _context.WorkoutSessions.Add(session);

        if (exerciseExists)
        {
            _context.Exercises.Add(new Exercise
            {
                Id = 5,
                Name = "Bench Press",
                EquipmentType = "Barbell",
                ExerciseType = "Strength",
                MuscleGroup = "Chest"
            });
        }

        await _context.SaveChangesAsync();
    }
    [TestMethod]
    public async Task AddSessionExerciseAsync_ValidData_ShouldAddExercise()
    {
        await SeedSessionAsync();

        var dto = new CreateSessionExerciseDto { ExerciseId = 5 };

        _repository.Setup(x => x.ExistsAsync(1, 5))
            .ReturnsAsync(false);

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(AddSessionExerciseResult.Success, result);

        _repository.Verify(
            x => x.AddAsync(It.Is<SessionExercise>(e =>
                e.WorkoutSessionId == 1 &&
                e.ExerciseId == 5)),
            Times.Once());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_SessionNotFound_ShouldNotAdd()
    {
        var dto = new CreateSessionExerciseDto { ExerciseId = 5 };

        var result = await _service.AddSessionExerciseAsync(999, dto);

        Assert.AreEqual(AddSessionExerciseResult.SessionNotFound, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_OtherUsersSession_ShouldNotAdd()
    {
        await SeedSessionAsync(userId: 3);

        var dto = new CreateSessionExerciseDto { ExerciseId = 5 };

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(AddSessionExerciseResult.SessionNotFound, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_CompletedSession_ShouldNotAdd()
    {
        await SeedSessionAsync(completed: true);

        var dto = new CreateSessionExerciseDto { ExerciseId = 5 };

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(
            AddSessionExerciseResult.SessionAlreadyCompleted, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_ExerciseNotFound_ShouldNotAdd()
    {
        await SeedSessionAsync(exerciseExists: false);

        var dto = new CreateSessionExerciseDto { ExerciseId = 999 };

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(AddSessionExerciseResult.ExerciseNotFound, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_AlreadyExists_ShouldNotAdd()
    {
        await SeedSessionAsync();

        var dto = new CreateSessionExerciseDto { ExerciseId = 5 };

        _repository.Setup(x => x.ExistsAsync(1, 5))
            .ReturnsAsync(true);

        var result = await _service.AddSessionExerciseAsync(1, dto);

        Assert.AreEqual(AddSessionExerciseResult.AlreadyExists, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionExerciseAsync_UnauthenticatedUser_ShouldThrow()
    {
        _userService.Setup(x => x.UserId).Returns((int?)null);

        var dto = new CreateSessionExerciseDto { ExerciseId = 5 };

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.AddSessionExerciseAsync(1, dto));

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionExercise>()),
            Times.Never());
    }
}
