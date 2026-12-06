using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies that incompatible legacy titles stop the schema migration without changing data.
/// </summary>
public class MovieTitleMigrationTests
{
    private const string PreviousMigration = "20261206141651_NormalizeMovieGenres";

    [Theory]
    [InlineData(true, 50011)]
    [InlineData(false, 50010)]
    public async Task UpgradeRejectsLegacyCollisionsAndOversizedTitles(bool duplicate, int errorNumber)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.GetService<IMigrator>().MigrateAsync(PreviousMigration);
        // The old schema accepts both inputs. The new collation treats the case and trailing-space variant as a duplicate.
        var incompatibleTitle = duplicate ? "sAmE tItLe " : new string('A', 201);
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO [Movies] ([Title], [Year], [Duration], [CatalogVersion])
            VALUES (N'Same title', 2025, 97, NEWID()),
                   ({incompatibleTitle}, 2024, 110, NEWID());
            """);

        // Act
        var exception = await Assert.ThrowsAsync<SqlException>(() => database.Database.MigrateAsync());

        // Assert
        Assert.Equal(errorNumber, exception.Number);
        Assert.Equal(PreviousMigration, (await database.Database.GetAppliedMigrationsAsync()).Last());
        var titles = await database.Database.SqlQueryRaw<string>("SELECT [Title] AS [Value] FROM [Movies]").ToListAsync();
        Assert.Contains("Same title", titles);
        Assert.Contains(incompatibleTitle, titles);
        await database.Database.ExecuteSqlRawAsync("UPDATE [Movies] SET [Title] = N'Resolved title' WHERE [Year] = 2024");
        await database.Database.MigrateAsync();
        Assert.Equal(2, await database.Movies.CountAsync());
    }
}
