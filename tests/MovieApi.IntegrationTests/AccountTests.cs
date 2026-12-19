using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MovieApi.Security;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies isolated account migrations and effective access for local users.
/// </summary>
public class AccountTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AccountMigrationPreservesCatalog(bool populated)
    {
        await using var database = new SqlServerTestDatabase();
        using var app = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var catalog = database.CreateContext();
        await catalog.Database.MigrateAsync();
        if (populated)
            await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        await using var scope = app.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<AccountDbContext>();

        await accounts.Database.MigrateAsync();
        await accounts.Database.MigrateAsync();

        Assert.Empty(await accounts.Users.ToListAsync());
        Assert.Equal(populated ? 1 : 0, await catalog.Movies.CountAsync());
        Assert.Empty(await catalog.Database.GetPendingMigrationsAsync());
    }
}
