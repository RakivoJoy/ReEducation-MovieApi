using System.Linq;
using Microsoft.AspNetCore.Identity;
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

    [Fact]
    public async Task RepeatedSeedProducesCumulativePermissions()
    {
        await using var database = new SqlServerTestDatabase();
        using var app = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<AccountDbContext>().Database.MigrateAsync();
        var roles = services.GetRequiredService<AccountRoles>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var principals = services.GetRequiredService<IUserClaimsPrincipalFactory<IdentityUser>>();

        await roles.SeedAsync();
        await roles.SeedAsync();

        string[] permissions = ["reviews.create", "reviews.delete", "catalog.write", "movies.delete"];
        foreach (var (role, count) in new[] { ("User", 1), ("Moderator", 3), ("Admin", 4) })
        {
            var user = new IdentityUser(role);
            Assert.True((await users.CreateAsync(user)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
            var principal = await principals.CreateAsync(user);
            Assert.Equal(permissions.Take(count).Order(), principal.FindAll("permission").Select(c => c.Value).Order());
        }
    }
}
