using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using MovieApi.Models;

namespace MovieApi.Data;

//EXPLANATION: MovieDatabaseInitializer was added to avoid a race condition when multiple instances of the application start at the same time and try to seed the database. The lock ensures that only one instance can seed the database at a time, preventing duplicate entries and potential conflicts.

/// <summary>Initializes the database and development movie catalog.</summary>
public static class MovieDatabaseInitializer
{
    /// <summary>Applies migrations, ensures the demo genres exist, and seeds an empty movie catalog.</summary>
    /// <param name="database">The scoped database context to initialize.</param>
    public static void Initialize(MovieDbContext database)
    {
        database.Database.Migrate();
        SeedDevelopmentCatalog(database);
    }

    private static void SeedDevelopmentCatalog(MovieDbContext database)
    {
        using var transaction = database.Database.BeginTransaction();
        // The transaction owns the lock so a second startup checks the catalog only after the first commits or rolls back.
        database.Database.ExecuteSqlRaw("""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = N'MovieApi.DemoCatalog',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 50001, 'Could not acquire the demo catalog seed lock.', 1;
            """);
        var genres = new Dictionary<string, Genre>(StringComparer.Ordinal);
        foreach (var name in DemoMovieCatalog.GenreNames)
        {
            var genre = database.Genres.SingleOrDefault(item => item.Name == name);
            if (genre is null)
            {
                genre = new Genre { Name = name };
                database.Genres.Add(genre);
            }

            genres.Add(name, genre);
        }

        // Preserve populated catalogs. EF uses the tracked genre instances when inserting join rows.
        if (!database.Movies.Any())
        {
            database.Movies.AddRange(DemoMovieCatalog.Create(genres));
        }
        database.SaveChanges();
        transaction.Commit();
    }
}
