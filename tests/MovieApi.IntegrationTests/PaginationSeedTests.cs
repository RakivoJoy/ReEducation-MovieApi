using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies that the pagination script seeds a migrated catalog and can safely run again.
/// </summary>
public class PaginationSeedTests
{
    [Fact]
    public async Task RunningSeedTwiceCreatesOneSetOfPracticeMovies()
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "seed-pagination-practice.sql"));

        // Act
        await database.Database.ExecuteSqlRawAsync(script);
        var firstCount = await database.Movies.CountAsync();
        await database.Database.ExecuteSqlRawAsync(script);

        // Assert
        Assert.Equal(100, firstCount);
        Assert.Equal(firstCount, await database.Movies.CountAsync());
    }
}
