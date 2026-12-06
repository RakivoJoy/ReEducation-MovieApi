using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MovieApi.Data;
using MovieApi.Models;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>Exercises migration discovery and relational constraints against SQL Server.</summary>
public sealed class MovieDatabaseTests
{
    [Fact]
    public async Task MigrationsAreDiscoveredAndAppliedFromData()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        string[] expected =
        [
            "20261127090738_InitialSqlServer",
            "20261202104142_AddMovieContentRating",
            "20261206141651_NormalizeMovieGenres",
            "20261206200810_EnforceUniqueMovieTitles"
        ];

        await database.Database.MigrateAsync();
        var applied = await database.Database.GetAppliedMigrationsAsync();

        Assert.Equal(expected, applied);
        Assert.Empty(await database.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task ContentRatingMigrationPreservesExistingMoviesAsUnrated()
    {
        // Arrange. Use the original SQL column list so the row exists before the new field.
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.GetService<IMigrator>().MigrateAsync("20261127090738_InitialSqlServer");
        await database.Database.ExecuteSqlRawAsync(
            "INSERT INTO [Movies] ([Title], [Year], [Genre], [Duration]) VALUES (N'Existing film', 2024, N'Drama', 110)");

        // Act
        await database.Database.MigrateAsync();
        var movie = await database.Movies.Include(movie => movie.Genres).SingleAsync();

        // Assert
        Assert.Equal("Existing film", movie.Title);
        Assert.Equal(2024, movie.Year);
        Assert.Equal("Drama", Assert.Single(movie.Genres).Name);
        Assert.Equal(110, movie.Duration);
        Assert.Null(movie.ContentRating);
    }

    [Fact]
    public async Task MovieDetailsRejectsSecondRecordForSameMovie()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var movie = CreateMovie("First movie", await MovieApiTestHost.FindGenreAsync(database));
        movie.Details = new MovieDetails { Synopsis = "Synopsis", Language = "English", Budget = 1000m };
        database.Movies.Add(movie);
        await database.SaveChangesAsync();
        database.ChangeTracker.Clear();
        var duplicate = new MovieDetails
        {
            MovieId = movie.Id, Synopsis = "Another synopsis", Language = "English", Budget = 2000m
        };
        database.MovieDetails.Add(duplicate);

        // Act
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => database.SaveChangesAsync());

        // Assert
        var sqlError = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(2601, sqlError.Number);
    }

    [Fact]
    public async Task MoviePersistsMultipleReviewsAndActorLinks()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var movie = CreateMovie("First movie", await MovieApiTestHost.FindGenreAsync(database));
        var otherMovie = CreateMovie("Second movie", await MovieApiTestHost.FindGenreAsync(database));
        var sharedActor = new Actor { Name = "Shared actor", BirthYear = 1984 };
        movie.Actors.Add(sharedActor);
        movie.Actors.Add(new Actor { Name = "Another actor", BirthYear = 1990 });
        otherMovie.Actors.Add(sharedActor);
        movie.Reviews.Add(new Review { ReviewerName = "First reviewer", Comment = "Review", Rating = 1 });
        movie.Reviews.Add(new Review { ReviewerName = "Second reviewer", Comment = "Review", Rating = 5 });
        database.Movies.AddRange(movie, otherMovie);
        int[] expectedRatings = [1, 5];
        string[] expectedActorNames = ["Another actor", "Shared actor"];

        // Act
        await database.SaveChangesAsync();
        database.ChangeTracker.Clear();
        var savedMovie = await database.Movies.Include(item => item.Reviews).Include(item => item.Actors)
            .AsSplitQuery().SingleAsync(item => item.Id == movie.Id);
        var savedActor = await database.Actors.Include(item => item.Movies)
            .SingleAsync(item => item.Id == sharedActor.Id);

        // Assert
        Assert.Equal(expectedRatings, savedMovie.Reviews.Select(review => review.Rating).Order());
        Assert.Equal(expectedActorNames, savedMovie.Actors.Select(actor => actor.Name).Order(StringComparer.Ordinal));
        Assert.Equal(new[] { movie.Id, otherMovie.Id }.Order(), savedActor.Movies.Select(item => item.Id).Order());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task ReviewRejectsRatingOutsideAllowedRange(int rating)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var movie = CreateMovie("First movie", await MovieApiTestHost.FindGenreAsync(database));
        movie.Reviews.Add(new Review { ReviewerName = "Reviewer", Comment = "Review", Rating = rating });
        database.Movies.Add(movie);

        // Act
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => database.SaveChangesAsync());

        // Assert
        var sqlError = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Equal(547, sqlError.Number);
    }

    private static Movie CreateMovie(string title, Genre genre) => new()
    {
        Title = title,
        Year = 2024,
        Genres = { genre },
        Duration = 110
    };
}
