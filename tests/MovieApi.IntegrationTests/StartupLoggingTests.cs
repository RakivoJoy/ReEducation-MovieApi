using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MovieApi.Data;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Checks startup diagnostics before the Development host accepts requests.
/// </summary>
public class StartupLoggingTests
{
    [Fact]
    public void FailedSeedingLogsOneCriticalEventAndAbortsStartup()
    {
        using var logs = new CatalogLogs();
        using var factory = new WebApplicationFactory<Program>();
        var failure = new InvalidOperationException("Simulated context failure");
        using var app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .UseSetting("SeedData:Enabled", "true")
            .ConfigureLogging(logging => logging.AddProvider(logs))
            .ConfigureTestServices(services => services.AddScoped<MovieDbContext>(_ => throw failure)));

        var thrown = Assert.Throws<InvalidOperationException>(() => app.Services);

        Assert.Same(failure, thrown);
        var critical = Assert.Single(logs.At(LogLevel.Critical));
        Assert.Contains("development database initialization", critical.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(failure.Message, critical.Message);
        Assert.Equal(nameof(InvalidOperationException), critical.Properties["ExceptionType"]);
        Assert.Null(critical.Exception);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SuccessfulStartupProducesNoCriticalEvent(bool seedEnabled)
    {
        using var logs = new CatalogLogs();
        await using var database = new SqlServerTestDatabase();
        using var factory = new WebApplicationFactory<Program>();
        using var app = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .UseSetting("ConnectionStrings:MovieApi", database.ConnectionString)
            .UseSetting("SeedData:Enabled", seedEnabled.ToString())
            .ConfigureLogging(logging => logging.AddProvider(logs)));

        using var client = MovieApiTestHost.CreateClient(app);

        Assert.Empty(logs.At(LogLevel.Critical));
    }
}
