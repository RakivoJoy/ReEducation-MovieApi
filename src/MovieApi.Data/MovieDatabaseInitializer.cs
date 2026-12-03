using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace MovieApi.Data;

//EXPLANATION: MovieDatabaseInitializer was added to avoid a race condition when multiple instances of the application start at the same time and try to seed the database. The lock ensures that only one instance can seed the database at a time, preventing duplicate entries and potential conflicts.

/// <summary>Initializes the database and development movie catalog.</summary>
public static class MovieDatabaseInitializer
{
    /// <summary>Applies migrations and seeds demo movies if the catalog is empty.</summary>
    /// <param name="database">The scoped database context to initialize.</param>
    public static void Initialize(MovieDbContext database)
    {
        database.Database.Migrate();
        SeedEmptyCatalog(database);
    }

    private static void SeedEmptyCatalog(MovieDbContext database)
    {
        using var transaction = database.Database.BeginTransaction();
        // The transaction owns the lock so a second startup checks the catalog only after the first commits or rolls back.
        database.Database.ExecuteSqlRaw("""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = N'MovieApi.DemoCatalog',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 50001, 'Could not acquire the demo catalog seed lock.', 1;
            """);
        // Preserve existing catalogs, including ones with only user-entered movies.
        if (database.Movies.Any())
        {
            return;
        }

        // EF saves the related entities and creates the join rows for the shared actor.
        database.Movies.AddRange(DemoMovieCatalog.Create());
        database.SaveChanges();
        transaction.Commit();
    }
}
