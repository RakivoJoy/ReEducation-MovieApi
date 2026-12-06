using System;
using System.Linq;
using System.Threading.Tasks;


using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using MovieApi.DTOs;
using MovieApi.Models;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies repeatable catalog initialization and development feature gating.</summary>
public class SeedDataTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DevelopmentStartupSeedsAnEmptyCatalogAndPreservesAnExistingCatalog(bool hasExistingMovie)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        // Match deployment by provisioning the database before starting either host.
        await database.GetService<IRelationalDatabaseCreator>().CreateAsync();
        if (hasExistingMovie)
        {
            await database.Database.MigrateAsync();
            database.Movies.Add(new Movie { Title = "Existing movie", Year = 2024, Genres = { await MovieApiTestHost.FindGenreAsync(database) }, Duration = 100 });
            await database.SaveChangesAsync();
        }

        // Act: Start two hosts against the same database.
        var catalogs = await Task.WhenAll(
            Task.Run(() => StartAndReadCatalogAsync(testDatabase)),
            Task.Run(() => StartAndReadCatalogAsync(testDatabase)));
        var firstCatalog = catalogs[0];
        var secondCatalog = catalogs[1];

        // Assert
        Assert.Equal(firstCatalog.Select(movie => movie.Id).Order(), secondCatalog.Select(movie => movie.Id).Order());
        var movies = await database.Movies.AsNoTracking()
            .Include(movie => movie.Genres)
            .Include(movie => movie.Details)
            .Include(movie => movie.Reviews)
            .Include(movie => movie.Actors)
            .AsSplitQuery()
            .ToListAsync();

        if (hasExistingMovie)
        {
            Assert.Equal("Existing movie", Assert.Single(secondCatalog).Title);
            Assert.Null(Assert.Single(movies).Details);
            return;
        }

        Assert.Equal(5, secondCatalog.Length);
        Assert.Equal(5, movies.Count);
        Assert.All(movies, movie =>
        {
            Assert.NotNull(movie.Details);
            Assert.Equal(movie.Id, movie.Details.MovieId);
            Assert.NotEmpty(movie.Reviews);
            Assert.All(movie.Reviews, review => Assert.InRange(review.Rating, 1, 5));
            Assert.NotEmpty(movie.Actors);
        });
        var arrival = Assert.Single(movies, movie => movie.Title == "Arrival");
        var enchanted = Assert.Single(movies, movie => movie.Title == "Enchanted");
        var sharedActor = Assert.Single(arrival.Actors.IntersectBy(enchanted.Actors.Select(actor => actor.Id), actor => actor.Id));
        Assert.Equal("Amy Adams", sharedActor.Name);
        var documentary = Assert.Single(movies, movie => movie.Genres.Any(genre => genre.Name == "Documentary"));
        Assert.Equal("Songs of the Salt Marsh", documentary.Title);
        Assert.Equal("G", documentary.ContentRating);
        Assert.Contains(movies, movie => movie.Title == "The Night Tram" && movie.Year == 1999);
        Assert.Contains(movies, movie => movie.Title == "A Seat at the Table" && movie.Genres.Any(genre => genre.Name == "Drama"));
    }

    [Theory]
    [InlineData("Development", false)]
    [InlineData("Production", true)]
    public async Task StartupSkipsMigrationsAndSeedingOutsideEnabledDevelopment(string environment, bool seedEnabled)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.GetService<IRelationalDatabaseCreator>().CreateAsync();
        using var factory = new WebApplicationFactory<Program>();
        using var app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("SeedData:Enabled", seedEnabled.ToString());
            builder.UseSetting("ConnectionStrings:MovieApi", testDatabase.ConnectionString);
        });
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        // Act
        using var response = await client.GetAsync("/WeatherForecast");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Empty(await database.Database.GetAppliedMigrationsAsync());
    }

    [Fact]
    public async Task StartupRestoresMissingReferenceGenresInAPopulatedCatalog()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        database.Movies.Add(new Movie
        {
            Title = "Existing", Year = 2024, Duration = 100,
            Genres = { await MovieApiTestHost.FindGenreAsync(database) }
        });
        await database.SaveChangesAsync();
        await database.Genres.Where(genre => genre.Name == "Documentary").ExecuteDeleteAsync();

        await StartAndReadCatalogAsync(testDatabase);
        await StartAndReadCatalogAsync(testDatabase);

        Assert.Equal(5, await database.Genres.CountAsync());
        Assert.True(await database.Genres.AnyAsync(genre => genre.Name == "Documentary"));
        Assert.Equal(1, await database.MovieGenres.CountAsync());
        Assert.Equal("Existing", (await database.Movies.SingleAsync()).Title);
    }

    [Fact]
    public async Task RepeatedStartupDoesNotReplaceAssignmentsOnAnExistingMovie()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var documentary = await MovieApiTestHost.FindGenreAsync(database, "Documentary");
        var custom = new Genre { Name = "Essay film" };
        database.Movies.Add(new Movie
        {
            Title = "Existing", Year = 2024, Duration = 100, Genres = { documentary, custom }
        });
        await database.SaveChangesAsync();

        await StartAndReadCatalogAsync(testDatabase);
        var afterRestart = await StartAndReadCatalogAsync(testDatabase);

        string[] expected = ["Documentary", "Essay film"];
        Assert.Equal(expected, Assert.Single(afterRestart).Genres);
        Assert.Equal(2, await database.MovieGenres.CountAsync());
    }

    private static async Task<MovieDto[]> StartAndReadCatalogAsync(SqlServerTestDatabase testDatabase)
    {
        using var factory = new WebApplicationFactory<Program>();
        using var app = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("SeedData:Enabled", "true");
            builder.UseSetting("ConnectionStrings:MovieApi", testDatabase.ConnectionString);
        });
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        return await client.GetFromJsonAsync<MovieDto[]>("/api/movies")
            ?? throw new InvalidOperationException("The movie catalog response was empty.");
    }
}
