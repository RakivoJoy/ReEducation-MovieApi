using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MovieApi.Controllers;
using MovieApi.Data;
using MovieApi.Services;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Exercises the Development logging rules without a test-specific minimum level.
/// </summary>
public class DevelopmentLoggingTests
{
    [Fact]
    public async Task OnlyMovieFiltersAreTracedOnMovieListRequests()
    {
        using var logs = new CatalogLogs();
        using var factory = new WebApplicationFactory<Program>();
        using var host = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development")
            .ConfigureLogging(logging => logging.AddProvider(logs)));
        await using var database = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(host, database);
        using var client = MovieApiTestHost.CreateClient(app);
        var loggers = app.Services.GetRequiredService<ILoggerFactory>();

        using var response = await client.GetAsync("/api/movies?genre=Drama&pageSize=200");

        response.EnsureSuccessStatusCode();
        var trace = Assert.Single(logs.For<MovieRepository>(LogLevel.Trace));
        Assert.Equal(true, trace.Properties["GenreApplied"]);
        Assert.False(loggers.CreateLogger<MoviesController>().IsEnabled(LogLevel.Debug));
        Assert.False(loggers.CreateLogger<MovieCatalog>().IsEnabled(LogLevel.Trace));
        var sql = loggers.CreateLogger("Microsoft.EntityFrameworkCore.Database.Command");
        Assert.False(sql.IsEnabled(LogLevel.Information));
        Assert.True(sql.IsEnabled(LogLevel.Warning));
    }
}
