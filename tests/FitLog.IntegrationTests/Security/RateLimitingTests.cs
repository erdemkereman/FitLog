using System.Net;
using System.Net.Http.Json;
using FitLog.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FitLog.IntegrationTests.Security;

[TestClass]
public class RateLimitingTests
{
    private FitLogWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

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
    }

    [TestMethod]
    public async Task Login_WhenRateLimitExceeded_Returns429()
    {
        var request = new
        {
            Identifier = "unknownuser",
            Password = "TestPassword123"
        };

        for (int i = 0; i < 5; i++)
        {
            using var response = await _client.PostAsJsonAsync(
                "/api/Auth/login", request);

            Assert.AreEqual(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        using var result = await _client.PostAsJsonAsync(
            "/api/Auth/login", request);

        Assert.AreEqual(
            HttpStatusCode.TooManyRequests,
            result.StatusCode);
    }

    [TestMethod]
    public async Task Register_WhenRateLimitExceeded_Returns429()
    {
        for (int i = 0; i < 3; i++)
        {
            var request = new
            {
                Username = $"testuser{i}",
                Email = $"testuser{i}@example.com",
                Password = "TestPassword123"
            };

            using var response = await _client.PostAsJsonAsync(
                "/api/Auth/register", request);

            Assert.AreEqual(
                HttpStatusCode.Created,
                response.StatusCode);
        }

        using var result = await _client.PostAsJsonAsync(
            "/api/Auth/register",
            new
            {
                Username = "testuser4",
                Email = "testuser4@example.com",
                Password = "TestPassword123"
            });

        Assert.AreEqual(
            HttpStatusCode.TooManyRequests,
            result.StatusCode);
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}