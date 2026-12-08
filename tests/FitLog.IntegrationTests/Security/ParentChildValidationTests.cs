using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FitLog.Api.Data;
using FitLog.Api.Entities;
using FitLog.Api.Enums;
using FitLog.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FitLog.IntegrationTests.Security;

[TestClass]
public class ParentChildValidationTests
{
    private FitLogWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    private int _workoutId;
    private int _secondWorkoutId;
    private int _exerciseId;
    private int _secondExerciseId;
    private int _workoutSetId;

    private const string WorkoutUrl = "/api/Workout";

    [TestInitialize]
    public void Setup()
    {
        _factory = new FitLogWebApplicationFactory();

        _client = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                AllowAutoRedirect = false
            });

        _factory.InitializeDatabase();

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<FitLogDbContext>();

        var user = new User
        {
            Username = "testuser",
            Email = "testuser@test.com",
            PasswordHash = "test-hash",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        context.Users.Add(user);
        context.SaveChanges();

        var workout = new Workout
        {
            UserId = user.Id,
            Name = "Push Day",
            Description = "Chest Workout",
            WorkoutDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        var secondWorkout = new Workout
        {
            UserId = user.Id,
            Name = "Second Push Day",
            Description = "Second Chest Workout",
            WorkoutDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        var exercise = new Exercise
        {
            Name = "Bench Press",
            MuscleGroup = "Chest",
            ExerciseType = "Strength",
            EquipmentType = "Barbell"
        };

        var secondExercise = new Exercise
        {
            Name = "Incline Bench Press",
            MuscleGroup = "Chest",
            ExerciseType = "Strength",
            EquipmentType = "Dumbbell"
        };

        context.Workouts.AddRange(workout, secondWorkout);
        context.Exercises.AddRange(exercise, secondExercise);
        context.SaveChanges();

        _workoutId = workout.Id;
        _secondWorkoutId = secondWorkout.Id;
        _exerciseId = exercise.Id;
        _secondExerciseId = secondExercise.Id;

        var workoutExercise = new WorkoutExercise
        {
            WorkoutId = workout.Id,
            ExerciseId = exercise.Id,
            Weight = 100,
            RepetitionCount = 10,
            SetCount = 3
        };

        var secondWorkoutExercise = new WorkoutExercise
        {
            WorkoutId = secondWorkout.Id,
            ExerciseId = exercise.Id,
            Weight = 80,
            RepetitionCount = 10,
            SetCount = 3
        };

        var alternativeExercise = new WorkoutExercise
        {
            WorkoutId = workout.Id,
            ExerciseId = secondExercise.Id,
            Weight = 60,
            RepetitionCount = 10,
            SetCount = 3
        };

        context.WorkoutExercises.AddRange(
            workoutExercise,
            secondWorkoutExercise,
            alternativeExercise);

        context.SaveChanges();

        var workoutSet = new WorkoutSet
        {
            WorkoutExerciseId = workoutExercise.Id,
            SetNumber = 1,
            Weight = 100,
            RepetitionCount = 10
        };

        context.WorkoutSets.Add(workoutSet);
        context.SaveChanges();

        _workoutSetId = workoutSet.Id;

        var token = JwtTokenHelper.GenerateToken(
            userId: user.Id,
            username: user.Username,
            role: "User");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    private string GetSetUrl(int workoutId, int exerciseId)
    {
        return $"{WorkoutUrl}/{workoutId}/exercises/{exerciseId}/sets/{_workoutSetId}";
    }

    private async Task<WorkoutSet?> GetStoredSetAsync()
    {
        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<FitLogDbContext>();

        return await context.WorkoutSets.FindAsync(_workoutSetId);
    }

    private async Task AssertSetUnchangedAsync()
    {
        var set = await GetStoredSetAsync();

        Assert.IsNotNull(set);
        Assert.AreEqual(1, set.SetNumber);
        Assert.AreEqual(100d, set.Weight);
        Assert.AreEqual(10, set.RepetitionCount);
    }

    [TestMethod]
    public async Task UpdateWorkoutSet_ValidParentIds_ShouldReturn204()
    {
        var dto = new
        {
            SetNumber = 2,
            Weight = 120,
            RepetitionCount = 8
        };

        var response = await _client.PutAsJsonAsync(
            GetSetUrl(_workoutId, _exerciseId),
            dto);

        Assert.AreEqual(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var set = await GetStoredSetAsync();

        Assert.IsNotNull(set);
        Assert.AreEqual(2, set.SetNumber);
        Assert.AreEqual(120d, set.Weight);
        Assert.AreEqual(8, set.RepetitionCount);
    }

    [TestMethod]
    public async Task UpdateWorkoutSet_WrongWorkoutId_ShouldReturn404()
    {
        var dto = new
        {
            SetNumber = 2,
            Weight = 120,
            RepetitionCount = 8
        };

        var response = await _client.PutAsJsonAsync(
            GetSetUrl(_secondWorkoutId, _exerciseId),
            dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        await AssertSetUnchangedAsync();
    }

    [TestMethod]
    public async Task UpdateWorkoutSet_WrongExerciseId_ShouldReturn404()
    {
        var dto = new
        {
            SetNumber = 2,
            Weight = 120,
            RepetitionCount = 8
        };

        var response = await _client.PutAsJsonAsync(
            GetSetUrl(_workoutId, _secondExerciseId),
            dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        await AssertSetUnchangedAsync();
    }

    [TestMethod]
    public async Task DeleteWorkoutSet_ValidParentIds_ShouldReturn204()
    {
        var response = await _client.DeleteAsync(
            GetSetUrl(_workoutId, _exerciseId));

        Assert.AreEqual(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var set = await GetStoredSetAsync();

        Assert.IsNull(set);
    }

    [TestMethod]
    public async Task DeleteWorkoutSet_WrongWorkoutId_ShouldReturn404()
    {
        var response = await _client.DeleteAsync(
            GetSetUrl(_secondWorkoutId, _exerciseId));

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        await AssertSetUnchangedAsync();
    }

    [TestMethod]
    public async Task DeleteWorkoutSet_WrongExerciseId_ShouldReturn404()
    {
        var response = await _client.DeleteAsync(
            GetSetUrl(_workoutId, _secondExerciseId));

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        await AssertSetUnchangedAsync();
    }
}