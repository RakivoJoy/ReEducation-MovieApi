using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MovieApi.DTOs;
using MovieApi.Service.Contracts;
using MovieApi.Services;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Checks catalog events against write outcomes from the SQL Server test host.
/// </summary>
public class MovieWriteLoggingTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("First movie", "Drama", false, MovieWriteStatus.Saved)]
    [InlineData("With cast", "Drama", true, MovieWriteStatus.Saved)]
    [InlineData("Invalid", "Unknown genre", false, MovieWriteStatus.InvalidGenres)]
    [InlineData("Arrival", "Drama", false, MovieWriteStatus.DuplicateTitle)]
    public async Task OnlySavedMoviesProduceCreationEvents(
        string title, string genre, bool withCast, MovieWriteStatus expected)
    {
        using var logs = new CatalogLogs();
        using var host = logs.Attach(factory, LogLevel.Information);
        await using var database = new SqlServerTestDatabase();
        using var app = await MovieApiTestHost.CreateAppAsync(host, database);
        var existing = await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        await using var scope = app.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<IMovieService>();
        var input = new MovieCreateDto { Title = title, Year = 2016, Duration = 90, Genres = [genre] };

        var result = withCast
            ? await catalog.CreateWithCastAsync(input,
                [new CastEntry { ActorId = existing.Actors.Single().Id, Role = "Lead" }], CancellationToken.None)
            : await catalog.CreateAsync(input, CancellationToken.None);

        Assert.Equal(expected, result.Status);
        var events = logs.For<MovieCatalog>(LogLevel.Information);
        if (expected != MovieWriteStatus.Saved)
        {
            Assert.Empty(events);
            return;
        }

        Assert.NotNull(result.Movie);
        Assert.True(result.Movie.Id > 0);
        Assert.Equal(result.Movie.Id, Assert.Single(events).Properties["MovieId"]);
    }
}
