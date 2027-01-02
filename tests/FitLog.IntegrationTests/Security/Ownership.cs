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
public class OwnershipTests
{
    private FitLogWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    private int _userAId;
    private int _userBId;
    private int _workoutAId;
    private int _workoutBId;
    private int _sessionAId;
    private int _sessionBId;

    private const string WorkoutUrl = "/api/Workout";
    private const string SessionUrl = "/api/WorkoutSession";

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
        _userBId = userB.Id;

        var workoutA = new Workout
        {
            UserId = _userAId,
            Name = "User A Workout",
            Description = "Chest Workout",
            WorkoutDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        var workoutB = new Workout
        {
            UserId = _userBId,
            Name = "User B Workout",
            Description = "Back Workout",
            WorkoutDate = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        context.Workouts.AddRange(workoutA, workoutB);
        context.SaveChanges();

        _workoutAId = workoutA.Id;
        _workoutBId = workoutB.Id;

        var sessionA = new WorkoutSession
        {
            WorkoutId = _workoutAId,
            StartedAt = DateTime.UtcNow.AddHours(-1),
            CompletedAt = null
        };

        var sessionB = new WorkoutSession
        {
            WorkoutId = _workoutBId,
            StartedAt = DateTime.UtcNow.AddHours(-1),
            CompletedAt = null
        };

        context.WorkoutSessions.AddRange(sessionA, sessionB);
        context.SaveChanges();

        _sessionAId = sessionA.Id;
        _sessionBId = sessionB.Id;

        Authenticate(_userAId, "userA");
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    private void Authenticate(
        int userId,
        string username,
        string role = "User")
    {
        var token = JwtTokenHelper.GenerateToken(
            userId: userId,
            username: username,
            role: role);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    [TestMethod]
    public async Task GetOwnWorkout_ShouldReturn200()
    {
        var response = await _client.GetAsync(
            $"{WorkoutUrl}/{_workoutAId}");

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetAnotherUsersWorkout_ShouldReturn404()
    {
        var response = await _client.GetAsync(
            $"{WorkoutUrl}/{_workoutBId}");

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task UpdateAnotherUsersWorkout_ShouldReturn404()
    {
        var dto = new UpdateWorkoutDto
        {
            Name = "Unauthorized Update",
            Description = "Unauthorized Description",
            WorkoutDate = DateTime.UtcNow
        };

        var response = await _client.PutAsJsonAsync(
            $"{WorkoutUrl}/{_workoutBId}", dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<FitLogDbContext>();

        var workout = await context.Workouts
            .FindAsync(_workoutBId);

        Assert.IsNotNull(workout);
        Assert.AreEqual("User B Workout", workout.Name);
    }

    [TestMethod]
    public async Task DeleteAnotherUsersWorkout_ShouldReturn404()
    {
        var response = await _client.DeleteAsync(
            $"{WorkoutUrl}/{_workoutBId}");

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<FitLogDbContext>();

        var workout = await context.Workouts
            .FindAsync(_workoutBId);

        Assert.IsNotNull(workout);
    }

    [TestMethod]
    public async Task GetWorkouts_ShouldReturnOnlyOwnWorkouts()
    {
        var response = await _client.GetAsync(WorkoutUrl);

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);

        var workouts = await response.Content
            .ReadFromJsonAsync<List<WorkoutDto>>();

        Assert.IsNotNull(workouts);
        Assert.AreEqual(1, workouts.Count);
        Assert.AreEqual("User A Workout", workouts[0].Name);
        Assert.AreEqual(_workoutAId, workouts[0].Id);
    }

    [TestMethod]
    public async Task GetWorkouts_AsUserB_ShouldReturnOnlyOwnWorkouts()
    {
        Authenticate(_userBId, "userB");

        var response = await _client.GetAsync(WorkoutUrl);

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);

        var workouts = await response.Content
            .ReadFromJsonAsync<List<WorkoutDto>>();

        Assert.IsNotNull(workouts);
        Assert.AreEqual(1, workouts.Count);
        Assert.AreEqual("User B Workout", workouts[0].Name);
        Assert.AreEqual(_workoutBId, workouts[0].Id);
    }

    [TestMethod]
    public async Task GetAnotherUsersWorkout_AsAdmin_ShouldReturn404()
    {
        Authenticate(_userAId, "userA", "Admin");

        var response = await _client.GetAsync(
            $"{WorkoutUrl}/{_workoutBId}");

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetAnotherUsersWorkoutExercises_ShouldReturn404()
    {
        var response = await _client.GetAsync(
            $"{WorkoutUrl}/{_workoutBId}/exercises");

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task CreateSession_FromOwnWorkout_ShouldReturn201()
    {
        var dto = new CreateWorkoutSessionDto
        {
            WorkoutId = _workoutAId
        };

        var response = await _client.PostAsJsonAsync(
            SessionUrl, dto);

        Assert.AreEqual(
            HttpStatusCode.Created,
            response.StatusCode);
    }

    [TestMethod]
    public async Task CreateSession_FromAnotherUsersWorkout_ShouldReturn404()
    {
        var dto = new CreateWorkoutSessionDto
        {
            WorkoutId = _workoutBId
        };

        var response = await _client.PostAsJsonAsync(
            SessionUrl, dto);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task ActiveSessions_ShouldReturnOnlyOwnUnfinishedSessions()
    {
        var response = await _client.GetAsync(SessionUrl + "/active");
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var sessions = await response.Content.ReadFromJsonAsync<List<WorkoutSessionHistoryDto>>();
        Assert.IsNotNull(sessions);
        Assert.AreEqual(1, sessions.Count);
        Assert.AreEqual(_sessionAId, sessions[0].Id);
        Assert.IsNull(sessions[0].CompletedAt);

        var complete = await _client.PatchAsync($"{SessionUrl}/{_sessionAId}/complete", null);
        Assert.AreEqual(HttpStatusCode.OK, complete.StatusCode);
        var remaining = await _client.GetFromJsonAsync<List<WorkoutSessionHistoryDto>>(SessionUrl + "/active");
        Assert.IsNotNull(remaining);
        Assert.AreEqual(0, remaining.Count);
    }

    [TestMethod]
    public async Task CreateWorkout_ShouldReturnPersistedId_NotClientId()
    {
        var response = await _client.PostAsJsonAsync(WorkoutUrl, new WorkoutDto
        {
            Id = _workoutBId,
            Name = "New Workout",
            Description = "New program",
            WorkoutDate = DateTime.UtcNow
        });
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var workout = await response.Content.ReadFromJsonAsync<WorkoutDto>();
        Assert.IsNotNull(workout);
        Assert.IsTrue(workout.Id > 0);
        Assert.AreNotEqual(_workoutBId, workout.Id);
        var detail = await _client.GetFromJsonAsync<WorkoutDto>($"{WorkoutUrl}/{workout.Id}");
        Assert.IsNotNull(detail);
        Assert.AreEqual(workout.Id, detail.Id);
    }

    [TestMethod]
    public async Task GetOwnSession_ShouldReturn200()
    {
        var response = await _client.GetAsync(
            $"{SessionUrl}/{_sessionAId}");

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetAnotherUsersSession_ShouldReturn404()
    {
        var response = await _client.GetAsync(
            $"{SessionUrl}/{_sessionBId}");

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [TestMethod]
    public async Task CompleteAnotherUsersSession_ShouldReturn404()
    {
        var response = await _client.PatchAsync(
            $"{SessionUrl}/{_sessionBId}/complete", null);

        Assert.AreEqual(
            HttpStatusCode.NotFound,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<FitLogDbContext>();

        var session = await context.WorkoutSessions
            .FindAsync(_sessionBId);

        Assert.IsNotNull(session);
        Assert.IsNull(session.CompletedAt);
    }

    [TestMethod]
    public async Task CompleteOwnSession_ShouldReturn200()
    {
        var response = await _client.PatchAsync(
            $"{SessionUrl}/{_sessionAId}/complete", null);

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);
    }
}