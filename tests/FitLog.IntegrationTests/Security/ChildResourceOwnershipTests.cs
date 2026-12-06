using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FitLog.Api.Data;
using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.Api.Enums;
using FitLog.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FitLog.IntegrationTests.Security;

[TestClass]
public class ChildResourceOwnershipTests
{
    private FitLogWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    private int _userAId;
    private int _workoutBId;
    private int _exerciseId;
    private int _secondExerciseId;
    private int _workoutSetBId;
    private int _sessionBId;
    private int _sessionExerciseBId;
    private int _completedSessionAId;

    private const string WorkoutUrl = "/api/Workout";
    private const string SessionUrl = "/api/WorkoutSession";

    private string ForeignExerciseUrl =>
        $"{WorkoutUrl}/{_workoutBId}/exercises/{_exerciseId}";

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

        var userA = new User
        {
            Username = "userA",
            Email = "userA@test.com",
            PasswordHash = "test-hash-a",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        var userB = new User
        {
            Username = "userB",
            Email = "userB@test.com",
            PasswordHash = "test-hash-b",
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        context.Users.AddRange(userA, userB);
        context.SaveChanges();

        _userAId = userA.Id;

        var workoutA = new Workout
        {
            UserId = userA.Id,
            Name = "User A Workout",
            Description = "Chest Workout",
            WorkoutDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        var workoutB = new Workout
        {
            UserId = userB.Id,
            Name = "User B Workout",
            Description = "Chest Workout",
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

        context.Workouts.AddRange(workoutA, workoutB);
        context.Exercises.AddRange(exercise, secondExercise);
        context.SaveChanges();

        _workoutBId = workoutB.Id;
        _exerciseId = exercise.Id;
        _secondExerciseId = secondExercise.Id;

        var workoutExerciseB = new WorkoutExercise
        {
            WorkoutId = workoutB.Id,
            ExerciseId = exercise.Id,
            Weight = 100,
            RepetitionCount = 10,
            SetCount = 3
        };

        context.WorkoutExercises.Add(workoutExerciseB);
        context.SaveChanges();

        var workoutSetB = new WorkoutSet
        {
            WorkoutExerciseId = workoutExerciseB.Id,
            SetNumber = 1,
            Weight = 100,
            RepetitionCount = 10
        };

        context.WorkoutSets.Add(workoutSetB);
        context.SaveChanges();

        _workoutSetBId = workoutSetB.Id;

        var activeSessionB = new WorkoutSession
        {
            WorkoutId = workoutB.Id,
            StartedAt = DateTime.UtcNow.AddHours(-1),
            CompletedAt = null
        };

        var completedSessionA = new WorkoutSession
        {
            WorkoutId = workoutA.Id,
            StartedAt = DateTime.UtcNow.AddDays(-3),
            CompletedAt = DateTime.UtcNow.AddDays(-3).AddHours(1)
        };

        var completedSessionB = new WorkoutSession
        {
            WorkoutId = workoutB.Id,
            StartedAt = DateTime.UtcNow.AddDays(-1),
            CompletedAt = DateTime.UtcNow.AddDays(-1).AddHours(1)
        };

        context.WorkoutSessions.AddRange(
            activeSessionB,
            completedSessionA,
            completedSessionB);

        context.SaveChanges();

        _sessionBId = activeSessionB.Id;
        _completedSessionAId = completedSessionA.Id;

        var activeExerciseB = new SessionExercise
        {
            WorkoutSessionId = activeSessionB.Id,
            ExerciseId = exercise.Id
        };

        var completedExerciseA = new SessionExercise
        {
            WorkoutSessionId = completedSessionA.Id,
            ExerciseId = exercise.Id
        };

        var completedExerciseB = new SessionExercise
        {
            WorkoutSessionId = completedSessionB.Id,
            ExerciseId = exercise.Id
        };

        context.SessionExercises.AddRange(
            activeExerciseB,
            completedExerciseA,
            completedExerciseB);

        context.SaveChanges();

        _sessionExerciseBId = activeExerciseB.Id;

        context.SessionSets.AddRange(
            new SessionSet
            {
                SessionExerciseId = completedExerciseA.Id,
                SetNumber = 1,
                Weight = 60m,
                RepetitionCount = 10
            },
            new SessionSet
            {
                SessionExerciseId = completedExerciseB.Id,
                SetNumber = 1,
                Weight = 120m,
                RepetitionCount = 5
            });

        context.SaveChanges();

        var token = JwtTokenHelper.GenerateToken(
            userId: _userAId,
            username: "userA",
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

    [TestMethod]
    public async Task AddExerciseToForeignWorkout_ShouldReturn404()
    {
        var dto = new
        {
            ExerciseId = _secondExerciseId,
            Weight = 60,
            RepetitionCount = 10,
            SetCount = 3
        };

        var response = await _client.PostAsJsonAsync(
            $"{WorkoutUrl}/{_workoutBId}/exercises", dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetForeignWorkoutExercises_ShouldReturn404()
    {
        var response = await _client.GetAsync(
            $"{WorkoutUrl}/{_workoutBId}/exercises");

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task UpdateForeignWorkoutExercise_ShouldReturn404()
    {
        var dto = new
        {
            Weight = 200,
            RepetitionCount = 5,
            SetCount = 4
        };

        var response = await _client.PutAsJsonAsync(
            ForeignExerciseUrl, dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task DeleteForeignWorkoutExercise_ShouldReturn404()
    {
        var response = await _client.DeleteAsync(
            ForeignExerciseUrl);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task AddSetToForeignWorkoutExercise_ShouldReturn404()
    {
        var dto = new
        {
            SetNumber = 2,
            Weight = 80,
            RepetitionCount = 10
        };

        var response = await _client.PostAsJsonAsync(
            $"{ForeignExerciseUrl}/sets", dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetForeignWorkoutSets_ShouldReturn404()
    {
        var response = await _client.GetAsync(
            $"{ForeignExerciseUrl}/sets");

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task UpdateForeignWorkoutSet_ShouldReturn404()
    {
        var dto = new
        {
            SetNumber = 1,
            Weight = 200,
            RepetitionCount = 5
        };

        var response = await _client.PutAsJsonAsync(
            $"{ForeignExerciseUrl}/sets/{_workoutSetBId}",
            dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<FitLogDbContext>();

        var set = await context.WorkoutSets
            .FindAsync(_workoutSetBId);

        Assert.IsNotNull(set);
        Assert.AreEqual(100d, set.Weight);
        Assert.AreEqual(10, set.RepetitionCount);
    }

    [TestMethod]
    public async Task DeleteForeignWorkoutSet_ShouldReturn404()
    {
        var response = await _client.DeleteAsync(
            $"{ForeignExerciseUrl}/sets/{_workoutSetBId}");

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<FitLogDbContext>();

        var set = await context.WorkoutSets
            .FindAsync(_workoutSetBId);

        Assert.IsNotNull(set);
    }

    [TestMethod]
    public async Task AddExerciseToForeignSession_ShouldReturn404()
    {
        var dto = new
        {
            ExerciseId = _secondExerciseId
        };

        var response = await _client.PostAsJsonAsync(
            $"{SessionUrl}/{_sessionBId}/exercises", dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task AddSetToForeignSessionExercise_ShouldReturn404()
    {
        var dto = new
        {
            SetNumber = 1,
            Weight = 80m,
            RepetitionCount = 10
        };

        var response = await _client.PostAsJsonAsync(
            $"/api/SessionExercise/{_sessionExerciseBId}/sets",
            dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetSessionHistory_ShouldReturnOnlyOwnSessions()
    {
        var response = await _client.GetAsync(
            $"{SessionUrl}/history");

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);

        var history = await response.Content
            .ReadFromJsonAsync<List<WorkoutSessionHistoryDto>>();

        Assert.IsNotNull(history);
        Assert.AreEqual(1, history.Count);
        Assert.AreEqual(_completedSessionAId, history[0].Id);
        Assert.AreEqual("User A Workout", history[0].WorkoutName);
    }

    [TestMethod]
    public async Task GetPreviousPerformance_ShouldReturnOnlyOwnPerformance()
    {
        var response = await _client.GetAsync(
            $"{SessionUrl}/exercises/{_exerciseId}/previous-performance");

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);

        using var document = System.Text.Json.JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var root = document.RootElement;

        Assert.AreEqual(
            "Bench Press",
            root.GetProperty("exerciseName").GetString());

        var sets = root.GetProperty("sessionSetDetails");

        Assert.AreEqual(1, sets.GetArrayLength());

        Assert.AreEqual(
            60m,
            sets[0].GetProperty("weight").GetDecimal());

        Assert.AreEqual(
            10,
            sets[0].GetProperty("repetitionCount").GetInt32());
    }
}