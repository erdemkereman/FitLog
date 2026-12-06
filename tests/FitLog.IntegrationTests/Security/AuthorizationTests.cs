using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FitLog.Api.Data;
using FitLog.Api.Dtos;
using FitLog.Api.Entities;
using FitLog.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace FitLog.IntegrationTests.Security;

[TestClass]
public class AuthorizationTests
{
    private FitLogWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;
    private int _exerciseId;

    private const string Url = "/api/Exercises";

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

        var exercise = new Exercise
        {
            Name = "Bench Press",
            MuscleGroup = "Chest",
            ExerciseType = "Strength",
            EquipmentType = "Barbell"
        };

        context.Exercises.Add(exercise);
        context.SaveChanges();

        _exerciseId = exercise.Id;
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    private void Authenticate(string role)
    {
        var token = JwtTokenHelper.GenerateToken(role: role);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    private CreateExerciseDto CreateDto()
    {
        return new CreateExerciseDto
        {
            Name = "Incline Bench Press",
            MuscleGroup = "Chest",
            ExerciseType = "Strength",
            EquipmentType = "Dumbbell"
        };
    }

    [TestMethod]
    public async Task GetExercises_AsUser_ShouldReturn200()
    {
        Authenticate("User");

        var response = await _client.GetAsync(Url);

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetExercises_AsAdmin_ShouldReturn200()
    {
        Authenticate("Admin");

        var response = await _client.GetAsync(Url);

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [TestMethod]
    public async Task CreateExercise_AsUser_ShouldReturn403()
    {
        Authenticate("User");

        var response = await _client.PostAsJsonAsync(
            Url, CreateDto());

        Assert.AreEqual(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [TestMethod]
    public async Task UpdateExercise_AsUser_ShouldReturn403()
    {
        Authenticate("User");

        var response = await _client.PutAsJsonAsync(
            $"{Url}/{_exerciseId}", CreateDto());

        Assert.AreEqual(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [TestMethod]
    public async Task DeleteExercise_AsUser_ShouldReturn403()
    {
        Authenticate("User");

        var response = await _client.DeleteAsync(
            $"{Url}/{_exerciseId}");

        Assert.AreEqual(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [TestMethod]
    public async Task CreateExercise_AsAdmin_ShouldReturn200()
    {
        Authenticate("Admin");

        var response = await _client.PostAsJsonAsync(
            Url, CreateDto());

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [TestMethod]
    public async Task UpdateExercise_AsAdmin_ShouldReturn204()
    {
        Authenticate("Admin");

        var response = await _client.PutAsJsonAsync(
            $"{Url}/{_exerciseId}", CreateDto());

        Assert.AreEqual(
            HttpStatusCode.NoContent,
            response.StatusCode);
    }

    [TestMethod]
    public async Task DeleteExercise_AsAdmin_ShouldReturn204()
    {
        Authenticate("Admin");

        var response = await _client.DeleteAsync(
            $"{Url}/{_exerciseId}");

        Assert.AreEqual(
            HttpStatusCode.NoContent,
            response.StatusCode);
    }
}