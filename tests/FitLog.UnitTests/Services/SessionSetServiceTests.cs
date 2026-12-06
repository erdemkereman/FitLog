
using FitLog.Api.Data;
using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enums;
using FitLog.Api.Interfaces;
using FitLog.Api.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace FitLog.UnitTests.Services;

[TestClass]
public class SessionSetServiceTests
{
    private FitLogDbContext _context = null!;
    private Mock<ISessionSetRepository> _repository = null!;
    private Mock<ICurrentUserService> _userService = null!;
    private SessionSetService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<FitLogDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new FitLogDbContext(options);

        _repository = new Mock<ISessionSetRepository>();
        _userService = new Mock<ICurrentUserService>();

        _userService.Setup(x => x.UserId).Returns(2);

        _service = new SessionSetService(
            _repository.Object,
            _context,
            _userService.Object
        );
    }

    [TestCleanup]
    public void Cleanup()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    private async Task SeedSessionExerciseAsync(
        int userId = 2,
        bool completed = false)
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

        var exercise = new Exercise
        {
            Id = 5,
            Name = "Bench Press",
            EquipmentType = "Barbell",
            ExerciseType = "Strength",
            MuscleGroup = "Chest"
        };

        var sessionExercise = new SessionExercise
        {
            Id = 10,
            WorkoutSessionId = 1,
            WorkoutSession = session,
            ExerciseId = 5,
            Exercise = exercise
        };

        _context.SessionExercises.Add(sessionExercise);

        await _context.SaveChangesAsync();
    }

    private CreateSessionSetDto CreateValidDto()
    {
        return new CreateSessionSetDto
        {
            SetNumber = 1,
            Weight = 60,
            RepetitionCount = 10
        };
    }

    [TestMethod]
    public async Task AddSessionSetAsync_ValidData_ShouldAddSet()
    {
        await SeedSessionExerciseAsync();

        var dto = CreateValidDto();

        _repository.Setup(x => x.ExistsAsync(10, 1))
            .ReturnsAsync(false);

        var result = await _service.AddSessionSetAsync(10, dto);

        Assert.AreEqual(AddSessionSetResult.Success, result);

        _repository.Verify(
            x => x.AddAsync(It.Is<SessionSet>(s =>
                s.SessionExerciseId == 10 &&
                s.SetNumber == dto.SetNumber &&
                s.Weight == dto.Weight &&
                s.RepetitionCount == dto.RepetitionCount)),
            Times.Once());
    }

    [TestMethod]
    public async Task AddSessionSetAsync_SessionExerciseNotFound_ShouldNotAdd()
    {
        var dto = CreateValidDto();

        var result = await _service.AddSessionSetAsync(999, dto);

        Assert.AreEqual(
            AddSessionSetResult.SessionExerciseNotFound, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionSetAsync_OtherUsersSession_ShouldNotAdd()
    {
        await SeedSessionExerciseAsync(userId: 3);

        var dto = CreateValidDto();

        var result = await _service.AddSessionSetAsync(10, dto);

        Assert.AreEqual(
            AddSessionSetResult.SessionExerciseNotFound, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionSetAsync_CompletedSession_ShouldNotAdd()
    {
        await SeedSessionExerciseAsync(completed: true);

        var dto = CreateValidDto();

        var result = await _service.AddSessionSetAsync(10, dto);

        Assert.AreEqual(
            AddSessionSetResult.SessionAlreadyCompleted, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionSetAsync_InvalidSetNumber_ShouldNotAdd()
    {
        await SeedSessionExerciseAsync();

        var dto = CreateValidDto();
        dto.SetNumber = 0;

        var result = await _service.AddSessionSetAsync(10, dto);

        Assert.AreEqual(AddSessionSetResult.InvalidSetData, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionSetAsync_NegativeWeight_ShouldNotAdd()
    {
        await SeedSessionExerciseAsync();

        var dto = CreateValidDto();
        dto.Weight = -10;

        var result = await _service.AddSessionSetAsync(10, dto);

        Assert.AreEqual(AddSessionSetResult.InvalidSetData, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionSetAsync_InvalidRepetitionCount_ShouldNotAdd()
    {
        await SeedSessionExerciseAsync();

        var dto = CreateValidDto();
        dto.RepetitionCount = 0;

        var result = await _service.AddSessionSetAsync(10, dto);

        Assert.AreEqual(AddSessionSetResult.InvalidSetData, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionSetAsync_AlreadyExists_ShouldNotAdd()
    {
        await SeedSessionExerciseAsync();

        var dto = CreateValidDto();

        _repository.Setup(x => x.ExistsAsync(10, 1))
            .ReturnsAsync(true);

        var result = await _service.AddSessionSetAsync(10, dto);

        Assert.AreEqual(AddSessionSetResult.AlreadyExists, result);

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task AddSessionSetAsync_UnauthenticatedUser_ShouldThrow()
    {
        _userService.Setup(x => x.UserId).Returns((int?)null);

        var dto = CreateValidDto();

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _service.AddSessionSetAsync(10, dto));

        _repository.Verify(
            x => x.AddAsync(It.IsAny<SessionSet>()),
            Times.Never());
    }
}
