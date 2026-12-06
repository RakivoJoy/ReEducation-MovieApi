using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>Exercises the genre migration against real legacy data and SQL Server constraints.</summary>
public class MovieGenreMigrationTests
{
    private const string PreviousMigration = "20261202104142_AddMovieContentRating";

    [Fact]
    public async Task UpgradeSharesGenresAndKeepsExistingMovieData()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        // The current model expects genre links. Insert legacy strings directly to exercise case and whitespace normalization.
        await database.Database.ExecuteSqlRawAsync("""
            INSERT INTO [Movies] ([Title], [Year], [Duration], [ContentRating], [Genre])
            VALUES (N'First', 2024, 110, N'PG', N'  Historical  '),
                   (N'Second', 2020, 100, NULL, N'historical'),
                   (N'Third', 2021, 120, NULL, N'documentary');
            """);

        await database.Database.MigrateAsync();

        var movies = await database.Movies.Include(movie => movie.Genres).OrderBy(movie => movie.Id).ToListAsync();
        Assert.Equal(3, movies.Count);
        Assert.Equal(2024, movies[0].Year);
        Assert.Equal(110, movies[0].Duration);
        Assert.Equal("PG", movies[0].ContentRating);
        var sharedGenre = Assert.Single(movies[0].Genres);
        Assert.Equal("Historical", sharedGenre.Name);
        Assert.Equal(sharedGenre.Id, Assert.Single(movies[1].Genres).Id);
        Assert.Equal("Documentary", Assert.Single(movies[2].Genres).Name);
        Assert.Equal(3, await database.MovieGenres.CountAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InvalidLegacyGenreAbortsUpgradeAndCanBeCorrected(bool blank)
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        // Older schemas allowed these values. The repair and retry exercise the failed migration's rollback.
        var invalidName = blank ? " \t\n " : new string('A', 101);
        await database.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO [Movies] ([Title], [Year], [Duration], [Genre]) VALUES (N'Existing', 2024, 110, {invalidName})");

        var error = await Assert.ThrowsAsync<SqlException>(() => database.Database.MigrateAsync());

        Assert.Equal(50002, error.Number);
        Assert.Equal(PreviousMigration, (await database.Database.GetAppliedMigrationsAsync()).Last());
        await database.Database.ExecuteSqlRawAsync("UPDATE [Movies] SET [Genre] = N'Drama';");
        await database.Database.MigrateAsync();
        var movie = await database.Movies.Include(movie => movie.Genres).SingleAsync();
        Assert.Equal("Drama", Assert.Single(movie.Genres).Name);
    }

    [Fact]
    public async Task DowngradeRestoresTheLegacyColumnForSingleGenreMovies()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        await database.Database.ExecuteSqlRawAsync("""
            INSERT INTO [Movies] ([Title], [Year], [Duration], [CatalogVersion])
            VALUES (N'Existing', 2024, 110, NEWID());
            INSERT INTO [MovieGenres] ([MovieId], [GenreId])
            SELECT movie.[Id], genre.[Id]
            FROM [Movies] AS movie CROSS JOIN [Genres] AS genre WHERE genre.[Name] = N'Drama';
            """);

        await database.GetService<IMigrator>().MigrateAsync(PreviousMigration);

        var names = await database.Database.SqlQueryRaw<string>("SELECT [Genre] AS [Value] FROM [Movies]").ToListAsync();
        Assert.Equal("Drama", Assert.Single(names));
    }

    [Fact]
    public async Task DowngradeRejectsLossOfMultipleAssignments()
    {
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        // Two links force the downgrade to confront a row that cannot be represented by the old column.
        await database.Database.ExecuteSqlRawAsync("""
            INSERT INTO [Movies] ([Title], [Year], [Duration], [CatalogVersion])
            VALUES (N'Existing', 2024, 110, NEWID());
            INSERT INTO [MovieGenres] ([MovieId], [GenreId])
            SELECT movie.[Id], genre.[Id]
            FROM [Movies] AS movie CROSS JOIN [Genres] AS genre WHERE genre.[Name] IN (N'Drama', N'Documentary');
            """);

        var error = await Assert.ThrowsAsync<SqlException>(() =>
            database.GetService<IMigrator>().MigrateAsync(PreviousMigration));

        Assert.Equal(50003, error.Number);
        Assert.Equal(2, await database.MovieGenres.CountAsync());
    }
}
