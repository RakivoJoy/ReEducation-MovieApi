using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MovieApi.DTOs;
using MovieApi.Models;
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

    [Theory]
    [InlineData("stale", MovieWriteStatus.Conflict)]
    [InlineData("race", MovieWriteStatus.Conflict)]
    [InlineData("current", MovieWriteStatus.Saved)]
    [InlineData("missing", MovieWriteStatus.Missing)]
    public async Task OnlyConflictingCastEditsProduceWarnings(string scenario, MovieWriteStatus expected)
    {
        using var logs = new CatalogLogs();
        using var host = logs.Attach(factory, LogLevel.Information);
        await using var database = new SqlServerTestDatabase();
        await using var competingContext = database.CreateContext();
        var movie = new Movie { Title = "Cast changes", Year = 2024, Duration = 90 };
        var race = new MovieApiTestHost.BeforeSave(async token =>
        {
            movie.CatalogVersion = Guid.NewGuid();
            await competingContext.SaveChangesAsync(token);
        });
        using var app = await MovieApiTestHost.CreateAppAsync(host, database, scenario == "race" ? race : null);
        competingContext.Movies.Add(movie);
        await competingContext.SaveChangesAsync();
        await using var scope = app.Services.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<IMovieService>();
        var id = scenario == "missing" ? movie.Id + 1 : movie.Id;
        var version = scenario == "stale" ? Guid.NewGuid() : movie.CatalogVersion;

        var result = await catalog.UpdateCastAsync(id, version, [], CancellationToken.None);

        Assert.Equal(expected, result.Status);
        var warnings = logs.For<MovieCatalog>(LogLevel.Warning);
        if (expected == MovieWriteStatus.Conflict)
        {
            var warning = Assert.Single(warnings);
            Assert.Equal(id, warning.Properties["MovieId"]);
            Assert.Equal(scenario == "stale" ? "version check" : "save", warning.Properties["Stage"]);
        }
        else
        {
            Assert.Empty(warnings);
        }
    }
}
