using FitLog.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace FitLog.IntegrationTests.Infrastructure;

public class FitLogWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection =
        new("Data Source=:memory:");

    public static readonly string JwtKey =
        Convert.ToBase64String(
            System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));

    public const string JwtIssuer = "FitLog.Test";
    public const string JwtAudience = "FitLog.Test.Client";

    public FitLogWebApplicationFactory()
    {
        _connection.Open();
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.ConfigureHostConfiguration(config =>
        {
            config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = JwtKey,
                    ["Jwt:Issuer"] = JwtIssuer,
                    ["Jwt:Audience"] = JwtAudience,
                    ["Jwt:ExpireMinutes"] = "60",
                    ["ConnectionStrings:DefaultConnection"] =
                        "Server=localhost;Database=FitLogTest;Trusted_Connection=True;"
                });
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<FitLogDbContext>();

            services.RemoveAll<
                DbContextOptions<FitLogDbContext>>();

            services.RemoveAll<
                IDbContextOptionsConfiguration<FitLogDbContext>>();

            services.AddDbContext<FitLogDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });
        });
    }

    public void InitializeDatabase()
    {
        using var scope = Services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<FitLogDbContext>();

        context.Database.EnsureCreated();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}