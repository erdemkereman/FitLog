using System.Net;
using FitLog.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FitLog.IntegrationTests;

[TestClass]
public class HealthTests
{
    [TestMethod]
    public async Task Liveness_WithoutDatabaseSchema_ReturnsOk()
    {
        using var factory = new FitLogWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        using var result = await client.GetAsync("/health/live");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
    }

    [TestMethod]
    public async Task Readiness_WithDatabaseSchema_ReturnsOk()
    {
        using var factory = new FitLogWebApplicationFactory();
        factory.InitializeDatabase();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        using var result = await client.GetAsync("/health/ready");

        Assert.AreEqual(HttpStatusCode.OK, result.StatusCode);
    }

    [TestMethod]
    public async Task Readiness_WithoutDatabaseSchema_ReturnsServiceUnavailable()
    {
        using var factory = new FitLogWebApplicationFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

        using var result = await client.GetAsync("/health/ready");

        Assert.AreEqual(HttpStatusCode.ServiceUnavailable, result.StatusCode);
        Assert.AreEqual("Unhealthy", await result.Content.ReadAsStringAsync());
    }
}
