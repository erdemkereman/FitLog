using System.Net;
using System.Net.Http.Headers;
using FitLog.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FitLog.IntegrationTests.Security;

[TestClass]
public class AuthenticationTests
{
    private FitLogWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    private const string Url = "/api/Workout";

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

    [TestCleanup]
    public void Cleanup()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    [TestMethod]
    public async Task GetWorkouts_WithoutToken_ShouldReturn401()
    {
        var response = await _client.GetAsync(Url);

        Assert.AreEqual(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetWorkouts_WithInvalidToken_ShouldReturn401()
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", "invalid-token");

        var response = await _client.GetAsync(Url);

        Assert.AreEqual(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetWorkouts_WithExpiredToken_ShouldReturn401()
    {
        var token = JwtTokenHelper.GenerateToken(expired: true);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync(Url);

        Assert.AreEqual(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetWorkouts_WithValidToken_ShouldReturn200()
    {
        var token = JwtTokenHelper.GenerateToken();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync(Url);

        Assert.AreEqual(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [TestMethod]
    public async Task GetWorkouts_WithTamperedToken_ShouldReturn401()
    {
        var token = JwtTokenHelper.GenerateToken();

        var parts = token.Split('.');

        parts[2] = (parts[2][0] == 'A' ? "B" : "A")
                   + parts[2].Substring(1);

        var tamperedToken = string.Join(".", parts);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", tamperedToken);

        var response = await _client.GetAsync(Url);

        Assert.AreEqual(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}