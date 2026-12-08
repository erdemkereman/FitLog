using FitLog.Api.Interfaces;
using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Services;
using Moq;
using FitLog.Api.Enum;

namespace FitLog.UnitTests.Services;

[TestClass]
public class WorkoutServiceTests
{
    private Mock<IWorkoutRepository> _repositoryMock = null!;
    private Mock<IExerciseRepository> _exerciseRepositoryMock = null!;
    private Mock<ICurrentUserService> _userService = null!;
    private WorkoutService _workoutService = null!;

    [TestInitialize]
    public void Setup()
    {
        _repositoryMock = new Mock<IWorkoutRepository>();
        _exerciseRepositoryMock = new Mock<IExerciseRepository>();
        _userService = new Mock<ICurrentUserService>();

        _workoutService = new WorkoutService(
            _exerciseRepositoryMock.Object,
            _repositoryMock.Object,
            _userService.Object);
    }

    [TestMethod]
    public async Task CreateWorkoutAsync_ValidData_ShouldCreateWorkout()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var dto = new WorkoutDto
        {
            Name = "Push Day",
            Description = "Chest and Triceps"
        };

        await _workoutService.CreateWorkoutAsync(dto);

        _repositoryMock.Verify(
            x => x.WorkoutCreateAsync(It.Is<Workout>(w =>
                w.UserId == 2 &&
                w.Name == dto.Name &&
                w.Description == dto.Description &&
                w.WorkoutDate == dto.WorkoutDate)),
            Times.Once());
    }

    [TestMethod]
    public async Task CreateWorkoutAsync_UnauthenticatedUser_ShouldThrowException()
    {
        _userService.Setup(x => x.UserId).Returns((int?)null);

        var dto = new WorkoutDto
        {
            Name = "Push Day",
            Description = "Chest and Triceps"
        };

        await Assert.ThrowsExactlyAsync<UnauthorizedAccessException>(
            () => _workoutService.CreateWorkoutAsync(dto));

        _repositoryMock.Verify(
            x => x.WorkoutCreateAsync(It.IsAny<Workout>()),
            Times.Never());
    }

    [TestMethod]
    public async Task GetAllWorkoutsAsync_ExistingWorkouts_ShouldReturnWorkouts()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        List<Workout> workouts = new List<Workout>
        {
            new Workout
            {
                Id = 1,
                UserId = 2,
                Name = "Push Day",
                Description = "Chest and Triceps",
                WorkoutDate = new DateTime(2026, 12, 1)
            },
            new Workout
            {
                Id = 2,
                UserId = 2,
                Name = "Pull Day",
                Description = "Back and Biceps",
                WorkoutDate = new DateTime(2026, 12, 2)
            }
        };

        _repositoryMock.Setup(x => x.GetAllWorkoutsAsync(2))
            .ReturnsAsync(workouts);

        var result = await _workoutService.GetAllWorkoutsAsync();

        Assert.AreEqual(workouts.Count, result.Count);

        Assert.AreEqual(workouts[0].Name, result[0].Name);
        Assert.AreEqual(workouts[0].Description, result[0].Description);
        Assert.AreEqual(workouts[0].WorkoutDate, result[0].WorkoutDate);

        Assert.AreEqual(workouts[1].Name, result[1].Name);
        Assert.AreEqual(workouts[1].Description, result[1].Description);
        Assert.AreEqual(workouts[1].WorkoutDate, result[1].WorkoutDate);

        _repositoryMock.Verify(
            x => x.GetAllWorkoutsAsync(2),
            Times.Once());
    }

    [TestMethod]
    public async Task GetAllWorkoutsAsync_NoWorkouts_ShouldReturnEmptyList()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        List<Workout> workouts = new List<Workout>();

        _repositoryMock.Setup(x => x.GetAllWorkoutsAsync(2))
            .ReturnsAsync(workouts);

        var result = await _workoutService.GetAllWorkoutsAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task GetWorkoutByIdAsync_ExistingWorkout_ShouldReturnWorkout()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        int workoutId = 1;

        Workout workout = new Workout
        {
            Id = 1
        };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(workoutId, 2))
            .ReturnsAsync(workout);

        var result = await _workoutService.GetWorkoutByIdAsync(workoutId);

        Assert.IsNotNull(result);

        Assert.AreEqual(workout.Name, result.Name);
        Assert.AreEqual(workout.Description, result.Description);
        Assert.AreEqual(workout.WorkoutDate, result.WorkoutDate);

        _repositoryMock.Verify(
            x => x.GetWorkoutByIdAsync(workoutId, 2),
            Times.Once());
    }

    [TestMethod]
    public async Task GetWorkoutByIdAsync_WorkoutNotFound_ShouldReturnNull()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        int workoutId = 999;

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(workoutId, 2))
            .ReturnsAsync((Workout?)null);

        var result = await _workoutService.GetWorkoutByIdAsync(workoutId);

        Assert.IsNull(result);

        _repositoryMock.Verify(
            x => x.GetWorkoutByIdAsync(workoutId, 2),
            Times.Once());
    }

    [TestMethod]
    public async Task UpdateWorkoutAsync_ValidData_ShouldUpdateWorkout()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        int workoutId = 1;

        var workout = new Workout
        {
            Id = workoutId,
            UserId = 2,
            Name = "Push Day",
            Description = "Old Description"
        };

        var dto = new UpdateWorkoutDto
        {
            Name = "Updated Push Day",
            Description = "New Description",
            WorkoutDate = new DateTime(2026, 12, 6)
        };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(workoutId, 2))
            .ReturnsAsync(workout);

        var result = await _workoutService
            .UpdateWorkoutAsync(workoutId, dto);

        Assert.IsTrue(result);

        Assert.AreEqual(dto.Name, workout.Name);
        Assert.AreEqual(dto.Description, workout.Description);
        Assert.AreEqual(dto.WorkoutDate, workout.WorkoutDate);

        _repositoryMock.Verify(
            x => x.UpdateWorkoutAsync(workout),
            Times.Once());
    }

    [TestMethod]
    public async Task UpdateWorkoutAsync_WorkoutNotFound_ShouldNotUpdate()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        int workoutId = 999;

        var dto = new UpdateWorkoutDto
        {
            Name = "Updated Workout",
            Description = "New Description",
            WorkoutDate = new DateTime(2026, 12, 6)
        };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(workoutId, 2))
            .ReturnsAsync((Workout?)null);

        var result = await _workoutService
            .UpdateWorkoutAsync(workoutId, dto);

        Assert.IsFalse(result);

        _repositoryMock.Verify(
            x => x.UpdateWorkoutAsync(It.IsAny<Workout>()),
            Times.Never());
    }

    [TestMethod]
    public async Task DeleteWorkoutAsync_ExistingWorkout_ShouldDeleteWorkout()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        int workoutId = 1;

        var workout = new Workout
        {
            Id = workoutId,
            UserId = 2,
            Name = "Push Day",
            Description = "Chest and Triceps"
        };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(workoutId, 2))
            .ReturnsAsync(workout);

        var result = await _workoutService.DeleteWorkoutAsync(workoutId);

        Assert.IsTrue(result);

        _repositoryMock.Verify(
            x => x.DeleteWorkoutAsync(workout),
            Times.Once());
    }

    [TestMethod]
    public async Task DeleteWorkoutAsync_WorkoutNotFound_ShouldNotDelete()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        int workoutId = 999;

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(workoutId, 2))
            .ReturnsAsync((Workout?)null);

        var result = await _workoutService.DeleteWorkoutAsync(workoutId);

        Assert.IsFalse(result);

        _repositoryMock.Verify(
            x => x.DeleteWorkoutAsync(It.IsAny<Workout>()),
            Times.Never());
    }

    [TestMethod]
    public async Task CreateWorkoutExerciseAsync_ValidData_ShouldAddExercise()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workout = new Workout { Id = 1, UserId = 2 };
        var exercise = new Exercise { Id = 5 };

        var dto = new AddExerciseToWorkoutDto
        {
            ExerciseId = 5,
            Weight = 60,
            RepetitionCount = 10,
            SetCount = 3
        };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(1, 2))
            .ReturnsAsync(workout);

        _exerciseRepositoryMock.Setup(x => x.GetExerciseAsync(5))
            .ReturnsAsync(exercise);

        _repositoryMock.Setup(x => x.WorkoutExerciseExistsAsync(1, 5))
            .ReturnsAsync(false);

        var result = await _workoutService
            .CreateWorkoutExerciseAsync(1, dto);

        Assert.AreEqual(AddExerciseToWorkoutResult.Success, result);

        _repositoryMock.Verify(
            x => x.AddWorkoutExerciseAsync(
                It.Is<WorkoutExercise>(w =>
                    w.WorkoutId == 1 &&
                    w.ExerciseId == 5 &&
                    w.Weight == dto.Weight &&
                    w.RepetitionCount == dto.RepetitionCount &&
                    w.SetCount == dto.SetCount)),
            Times.Once());
    }

    [TestMethod]
    public async Task CreateWorkoutExerciseAsync_WorkoutNotFound_ShouldNotAddExercise()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var dto = new AddExerciseToWorkoutDto { ExerciseId = 5 };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(999, 2))
            .ReturnsAsync((Workout?)null);

        var result = await _workoutService
            .CreateWorkoutExerciseAsync(999, dto);

        Assert.AreEqual(AddExerciseToWorkoutResult.WorkoutNotFound, result);

        _repositoryMock.Verify(
            x => x.AddWorkoutExerciseAsync(It.IsAny<WorkoutExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task CreateWorkoutExerciseAsync_ExerciseNotFound_ShouldNotAddExercise()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workout = new Workout { Id = 1, UserId = 2 };
        var dto = new AddExerciseToWorkoutDto { ExerciseId = 999 };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(1, 2))
            .ReturnsAsync(workout);

        _exerciseRepositoryMock.Setup(x => x.GetExerciseAsync(999))
            .ReturnsAsync((Exercise?)null);

        var result = await _workoutService
            .CreateWorkoutExerciseAsync(1, dto);

        Assert.AreEqual(AddExerciseToWorkoutResult.ExerciseNotFound, result);

        _repositoryMock.Verify(
            x => x.AddWorkoutExerciseAsync(It.IsAny<WorkoutExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task CreateWorkoutExerciseAsync_AlreadyExists_ShouldNotAddExercise()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workout = new Workout { Id = 1, UserId = 2 };
        var exercise = new Exercise { Id = 5 };
        var dto = new AddExerciseToWorkoutDto { ExerciseId = 5 };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(1, 2))
            .ReturnsAsync(workout);

        _exerciseRepositoryMock.Setup(x => x.GetExerciseAsync(5))
            .ReturnsAsync(exercise);

        _repositoryMock.Setup(x => x.WorkoutExerciseExistsAsync(1, 5))
            .ReturnsAsync(true);

        var result = await _workoutService
            .CreateWorkoutExerciseAsync(1, dto);

        Assert.AreEqual(AddExerciseToWorkoutResult.AlreadyExists, result);

        _repositoryMock.Verify(
            x => x.AddWorkoutExerciseAsync(It.IsAny<WorkoutExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task GetWorkoutExercisesAsync_ExistingWorkout_ShouldReturnExercises()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workout = new Workout { Id = 1, UserId = 2 };

        var exercises = new List<WorkoutExercise>
        {
            new WorkoutExercise
            {
                Id = 1,
                WorkoutId = 1,
                ExerciseId = 5,
                Exercise = new Exercise
                {
                    Id = 5,
                    Name = "Bench Press"
                },
                Weight = 60,
                RepetitionCount = 10,
                SetCount = 3
            }
        };

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(1, 2))
            .ReturnsAsync(workout);

        _repositoryMock.Setup(x => x.GetWorkoutExercisesAsync(1))
            .ReturnsAsync(exercises);

        var result = await _workoutService.GetWorkoutExercisesAsync(1);

        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(exercises[0].ExerciseId, result[0].ExerciseId);
        Assert.AreEqual(exercises[0].Exercise.Name, result[0].ExerciseName);
        Assert.AreEqual(exercises[0].Weight, result[0].Weight);
        Assert.AreEqual(exercises[0].RepetitionCount, result[0].RepetitionCount);
        Assert.AreEqual(exercises[0].SetCount, result[0].SetCount);

        _repositoryMock.Verify(
            x => x.GetWorkoutByIdAsync(1, 2),
            Times.Once());

        _repositoryMock.Verify(
            x => x.GetWorkoutExercisesAsync(1),
            Times.Once());
    }

    [TestMethod]
    public async Task GetWorkoutExercisesAsync_WorkoutNotFound_ShouldReturnNull()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        _repositoryMock.Setup(x => x.GetWorkoutByIdAsync(999, 2))
            .ReturnsAsync((Workout?)null);

        var result = await _workoutService.GetWorkoutExercisesAsync(999);

        Assert.IsNull(result);

        _repositoryMock.Verify(
            x => x.GetWorkoutExercisesAsync(It.IsAny<int>()),
            Times.Never());
    }

    [TestMethod]
    public async Task UpdateWorkoutExerciseAsync_ValidData_ShouldUpdateExercise()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workoutExercise = new WorkoutExercise
        {
            Id = 1,
            WorkoutId = 1,
            ExerciseId = 5,
            Weight = 50,
            RepetitionCount = 8,
            SetCount = 3
        };

        var dto = new UpdateWorkoutExerciseDto
        {
            Weight = 70,
            RepetitionCount = 12,
            SetCount = 4
        };

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 5, 2))
            .ReturnsAsync(workoutExercise);

        var result = await _workoutService
            .UpdateWorkoutExerciseAsync(1, 5, dto);

        Assert.IsTrue(result);
        Assert.AreEqual(dto.Weight, workoutExercise.Weight);
        Assert.AreEqual(dto.RepetitionCount, workoutExercise.RepetitionCount);
        Assert.AreEqual(dto.SetCount, workoutExercise.SetCount);

        _repositoryMock.Verify(
            x => x.UpdateWorkoutExerciseAsync(workoutExercise),
            Times.Once());
    }

    [TestMethod]
    public async Task UpdateWorkoutExerciseAsync_NotFound_ShouldNotUpdate()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var dto = new UpdateWorkoutExerciseDto
        {
            Weight = 70,
            RepetitionCount = 10,
            SetCount = 3
        };

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 999, 2))
            .ReturnsAsync((WorkoutExercise?)null);

        var result = await _workoutService
            .UpdateWorkoutExerciseAsync(1, 999, dto);

        Assert.IsFalse(result);

        _repositoryMock.Verify(
            x => x.UpdateWorkoutExerciseAsync(It.IsAny<WorkoutExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task DeleteWorkoutExerciseAsync_ExistingExercise_ShouldDelete()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workoutExercise = new WorkoutExercise
        {
            Id = 1,
            WorkoutId = 1,
            ExerciseId = 5
        };

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 5, 2))
            .ReturnsAsync(workoutExercise);

        var result = await _workoutService.DeleteWorkoutExerciseAsync(1, 5);

        Assert.IsTrue(result);

        _repositoryMock.Verify(
            x => x.DeleteWorkoutExerciseAsync(workoutExercise),
            Times.Once());
    }

    [TestMethod]
    public async Task DeleteWorkoutExerciseAsync_NotFound_ShouldNotDelete()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 999, 2))
            .ReturnsAsync((WorkoutExercise?)null);

        var result = await _workoutService
            .DeleteWorkoutExerciseAsync(1, 999);

        Assert.IsFalse(result);

        _repositoryMock.Verify(
            x => x.DeleteWorkoutExerciseAsync(It.IsAny<WorkoutExercise>()),
            Times.Never());
    }

    [TestMethod]
    public async Task CreateWorkoutSetAsync_ValidData_ShouldCreateSet()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workoutExercise = new WorkoutExercise
        {
            Id = 10,
            WorkoutId = 1,
            ExerciseId = 5
        };

        var dto = new CreateWorkoutSetDto
        {
            SetNumber = 1,
            Weight = 60,
            RepetitionCount = 10
        };

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 5, 2))
            .ReturnsAsync(workoutExercise);

        _repositoryMock.Setup(x => x.WorkoutSetExistsAsync(10, 1))
            .ReturnsAsync(false);

        var result = await _workoutService.CreateWorkoutSetAsync(1, 5, dto);

        Assert.AreEqual(AddWorkoutSetResult.Success, result);

        _repositoryMock.Verify(
            x => x.AddWorkoutSetAsync(
                It.Is<WorkoutSet>(s =>
                    s.WorkoutExerciseId == 10 &&
                    s.SetNumber == dto.SetNumber &&
                    s.Weight == dto.Weight &&
                    s.RepetitionCount == dto.RepetitionCount)),
            Times.Once());
    }

    [TestMethod]
    public async Task CreateWorkoutSetAsync_WorkoutExerciseNotFound_ShouldNotCreateSet()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var dto = new CreateWorkoutSetDto
        {
            SetNumber = 1,
            Weight = 60,
            RepetitionCount = 10
        };

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 999, 2))
            .ReturnsAsync((WorkoutExercise?)null);

        var result = await _workoutService
            .CreateWorkoutSetAsync(1, 999, dto);

        Assert.AreEqual(AddWorkoutSetResult.WorkoutExerciseNotFound, result);

        _repositoryMock.Verify(
            x => x.AddWorkoutSetAsync(It.IsAny<WorkoutSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task CreateWorkoutSetAsync_AlreadyExists_ShouldNotCreateSet()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workoutExercise = new WorkoutExercise
        {
            Id = 10,
            WorkoutId = 1,
            ExerciseId = 5
        };

        var dto = new CreateWorkoutSetDto
        {
            SetNumber = 1,
            Weight = 60,
            RepetitionCount = 10
        };

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 5, 2))
            .ReturnsAsync(workoutExercise);

        _repositoryMock.Setup(x => x.WorkoutSetExistsAsync(10, 1))
            .ReturnsAsync(true);

        var result = await _workoutService.CreateWorkoutSetAsync(1, 5, dto);

        Assert.AreEqual(AddWorkoutSetResult.AlreadyExists, result);

        _repositoryMock.Verify(
            x => x.AddWorkoutSetAsync(It.IsAny<WorkoutSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task GetWorkoutSetsAsync_ExistingSets_ShouldReturnSets()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workoutExercise = new WorkoutExercise
        {
            Id = 10,
            WorkoutId = 1,
            ExerciseId = 5
        };

        var sets = new List<WorkoutSet>
        {
            new WorkoutSet
            {
                Id = 1,
                WorkoutExerciseId = 10,
                SetNumber = 1,
                Weight = 60,
                RepetitionCount = 10
            },
            new WorkoutSet
            {
                Id = 2,
                WorkoutExerciseId = 10,
                SetNumber = 2,
                Weight = 65,
                RepetitionCount = 8
            }
        };

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 5, 2))
            .ReturnsAsync(workoutExercise);

        _repositoryMock.Setup(x => x.GetWorkoutSetsAsync(10))
            .ReturnsAsync(sets);

        var result = await _workoutService.GetWorkoutSetsAsync(1, 5);

        Assert.IsNotNull(result);
        Assert.AreEqual(sets.Count, result.Count);

        for (int i = 0; i < sets.Count; i++)
        {
            Assert.AreEqual(sets[i].Id, result[i].Id);
            Assert.AreEqual(sets[i].SetNumber, result[i].SetNumber);
            Assert.AreEqual(sets[i].Weight, result[i].Weight);
            Assert.AreEqual(sets[i].RepetitionCount, result[i].RepetitionCount);
        }

        _repositoryMock.Verify(
            x => x.GetWorkoutExerciseAsync(1, 5, 2),
            Times.Once());

        _repositoryMock.Verify(
            x => x.GetWorkoutSetsAsync(10),
            Times.Once());
    }

    [TestMethod]
    public async Task GetWorkoutSetsAsync_WorkoutExerciseNotFound_ShouldReturnNull()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        _repositoryMock.Setup(x => x.GetWorkoutExerciseAsync(1, 999, 2))
            .ReturnsAsync((WorkoutExercise?)null);

        var result = await _workoutService.GetWorkoutSetsAsync(1, 999);

        Assert.IsNull(result);

        _repositoryMock.Verify(
            x => x.GetWorkoutSetsAsync(It.IsAny<int>()),
            Times.Never());
    }

    [TestMethod]
    public async Task UpdateWorkoutSetAsync_ValidData_ShouldUpdateSet()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workoutSet = new WorkoutSet
        {
            Id = 1,
            WorkoutExerciseId = 10,
            SetNumber = 1,
            Weight = 60,
            RepetitionCount = 10
        };

        var dto = new UpdateWorkoutSetDto
        {
            SetNumber = 2,
            Weight = 70,
            RepetitionCount = 8
        };

        _repositoryMock.Setup(x => x.GetWorkoutSetAsync(1, 5, 1, 2))
            .ReturnsAsync(workoutSet);

        _repositoryMock.Setup(x => x.WorkoutSetExistsForUpdateAsync(10, 2, 1))
            .ReturnsAsync(false);

        var result = await _workoutService
            .UpdateWorkoutSetAsync(1, 5, 1, dto);

        Assert.AreEqual(UpdateWorkoutSetResult.Success, result);
        Assert.AreEqual(dto.SetNumber, workoutSet.SetNumber);
        Assert.AreEqual(dto.Weight, workoutSet.Weight);
        Assert.AreEqual(dto.RepetitionCount, workoutSet.RepetitionCount);

        _repositoryMock.Verify(
            x => x.GetWorkoutSetAsync(1, 5, 1, 2),
            Times.Once());

        _repositoryMock.Verify(
            x => x.UpdateWorkoutSetAsync(workoutSet),
            Times.Once());
    }

    [TestMethod]
    public async Task UpdateWorkoutSetAsync_NotFound_ShouldNotUpdate()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var dto = new UpdateWorkoutSetDto
        {
            SetNumber = 1,
            Weight = 70,
            RepetitionCount = 8
        };

        _repositoryMock.Setup(x => x.GetWorkoutSetAsync(1, 5, 999, 2))
            .ReturnsAsync((WorkoutSet?)null);

        var result = await _workoutService
            .UpdateWorkoutSetAsync(1, 5, 999, dto);

        Assert.AreEqual(UpdateWorkoutSetResult.WorkoutSetNotFound, result);

        _repositoryMock.Verify(
            x => x.GetWorkoutSetAsync(1, 5, 999, 2),
            Times.Once());

        _repositoryMock.Verify(
            x => x.UpdateWorkoutSetAsync(It.IsAny<WorkoutSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task UpdateWorkoutSetAsync_AlreadyExists_ShouldNotUpdate()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workoutSet = new WorkoutSet
        {
            Id = 1,
            WorkoutExerciseId = 10,
            SetNumber = 1,
            Weight = 60,
            RepetitionCount = 10
        };

        var dto = new UpdateWorkoutSetDto
        {
            SetNumber = 2,
            Weight = 70,
            RepetitionCount = 8
        };

        _repositoryMock.Setup(x => x.GetWorkoutSetAsync(1, 5, 1, 2))
            .ReturnsAsync(workoutSet);

        _repositoryMock.Setup(x => x.WorkoutSetExistsForUpdateAsync(10, 2, 1))
            .ReturnsAsync(true);

        var result = await _workoutService
            .UpdateWorkoutSetAsync(1, 5, 1, dto);

        Assert.AreEqual(UpdateWorkoutSetResult.AlreadyExists, result);

        _repositoryMock.Verify(
            x => x.GetWorkoutSetAsync(1, 5, 1, 2),
            Times.Once());

        _repositoryMock.Verify(
            x => x.UpdateWorkoutSetAsync(It.IsAny<WorkoutSet>()),
            Times.Never());
    }

    [TestMethod]
    public async Task DeleteWorkoutSetAsync_ExistingSet_ShouldDelete()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        var workoutSet = new WorkoutSet
        {
            Id = 1,
            WorkoutExerciseId = 10,
            SetNumber = 1
        };

        _repositoryMock.Setup(x => x.GetWorkoutSetAsync(1, 5, 1, 2))
            .ReturnsAsync(workoutSet);

        var result = await _workoutService.DeleteWorkoutSetAsync(1, 5, 1);

        Assert.IsTrue(result);

        _repositoryMock.Verify(
            x => x.GetWorkoutSetAsync(1, 5, 1, 2),
            Times.Once());

        _repositoryMock.Verify(
            x => x.DeleteWorkoutSetAsync(workoutSet),
            Times.Once());
    }

    [TestMethod]
    public async Task DeleteWorkoutSetAsync_NotFound_ShouldNotDelete()
    {
        _userService.Setup(x => x.UserId).Returns(2);

        _repositoryMock.Setup(x => x.GetWorkoutSetAsync(1, 5, 999, 2))
            .ReturnsAsync((WorkoutSet?)null);

        var result = await _workoutService.DeleteWorkoutSetAsync(1, 5, 999);

        Assert.IsFalse(result);

        _repositoryMock.Verify(
            x => x.GetWorkoutSetAsync(1, 5, 999, 2),
            Times.Once());

        _repositoryMock.Verify(
            x => x.DeleteWorkoutSetAsync(It.IsAny<WorkoutSet>()),
            Times.Never());
    }
}