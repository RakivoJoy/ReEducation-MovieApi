using System;
using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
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
        // Arrange
        await using var database = new SqlServerTestDatabase();
        using var app = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var catalog = database.CreateContext();
        await catalog.Database.MigrateAsync();
        if (populated)
            await MovieApiTestHost.AddMovieWithRelationsAsync(app);
        await using var scope = app.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<AccountDbContext>();

        // Act. A second migration simulates restarting an already initialized host.
        await accounts.Database.MigrateAsync();
        await accounts.Database.MigrateAsync();

        // Assert
        Assert.Empty(await accounts.Users.ToListAsync());
        Assert.Equal(populated ? 1 : 0, await catalog.Movies.CountAsync());
        Assert.Empty(await catalog.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task RetiringIssuerPreservesExistingAccountAcrossRollback()
    {
        // Arrange. Use the last schema with an active issuer and an existing moderator.
        await using var database = new SqlServerTestDatabase();
        using var app = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var accounts = services.GetRequiredService<AccountDbContext>();
        const string previous = "20261219191717_AddAuthorizationCodes";
        await accounts.Database.MigrateAsync(previous);
        await services.GetRequiredService<AccountRoles>().SeedAsync();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "aZ7!";
        var user = new IdentityUser("existing");
        Assert.True((await users.CreateAsync(user, password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, "Moderator")).Succeeded);

        // Act. Exercise both directions before reading the account from SQL again.
        await accounts.Database.MigrateAsync();
        await accounts.Database.MigrateAsync(previous);
        await accounts.Database.MigrateAsync();
        accounts.ChangeTracker.Clear();

        // Assert
        var restored = (await users.FindByNameAsync("existing"))!;
        Assert.True(await users.CheckPasswordAsync(restored, password));
        Assert.Equal("Moderator", Assert.Single(await users.GetRolesAsync(restored)));
    }

    [Fact]
    public async Task RepeatedSeedProducesCumulativePermissions()
    {
        // Arrange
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
        string[] permissions = ["reviews.create", "reviews.delete", "catalog.write", "movies.delete"];
        var accounts = new[] { (User: new IdentityUser("User"), Count: 1),
            (User: new IdentityUser("Moderator"), Count: 3), (User: new IdentityUser("Admin"), Count: 4) };
        foreach (var (user, _) in accounts)
        {
            Assert.True((await users.CreateAsync(user)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, user.UserName!)).Succeeded);
        }

        // Act. Reapply the seed after accounts already belong to these roles.
        await roles.SeedAsync();

        // Assert against effective claims, including duplicates that a second seed might add.
        foreach (var (user, count) in accounts)
        {
            var principal = await principals.CreateAsync(user);
            Assert.Equal(permissions.Take(count).Order(), principal.FindAll("permission").Select(c => c.Value).Order());
        }
    }

    [Theory]
    [InlineData("missing", typeof(FileNotFoundException))]
    [InlineData("empty", typeof(InvalidOperationException))]
    public async Task InvalidInputCannotProvisionAccounts(string scenario, Type error)
    {
        // Arrange
        await using var database = new SqlServerTestDatabase();
        using var app = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<AccountDbContext>().Database.MigrateAsync();
        var seed = services.GetRequiredService<AccountProvisioner>();
        var directory = Directory.CreateTempSubdirectory();
        var file = Path.Combine(directory.FullName, "teachers.json");
        try
        {
            if (scenario == "empty")
                await File.WriteAllTextAsync(file, "{}");

            // Act
            var failure = await Record.ExceptionAsync(() => seed.SeedAsync(file, false));

            // Assert
            Assert.IsType(error, failure);
            Assert.Empty(await services.GetRequiredService<AccountDbContext>().Users.ToListAsync());
        }
        finally
        {
            File.Delete(file);
            directory.Delete();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RepeatedProvisioningPreservesExistingCredentialsAndRoles(bool hasUnexpectedRole)
    {
        // Arrange. Use temporary inputs so these tests never touch the owner's provisioning files.
        await using var database = new SqlServerTestDatabase();
        using var app = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:MovieApi", database.ConnectionString));
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<AccountDbContext>().Database.MigrateAsync();
        var seed = services.GetRequiredService<AccountProvisioner>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var password = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)) + "aZ7!";
        var directory = Directory.CreateTempSubdirectory();
        var file = Path.Combine(directory.FullName, "teachers.json");
        try
        {
            await File.WriteAllTextAsync(file, JsonSerializer.Serialize(new { testuser = password, testmoderator = password + "M" }));
            await seed.SeedAsync(file, false);
            var user = (await users.FindByNameAsync("testuser"))!;
            if (hasUnexpectedRole)
                Assert.True((await users.AddToRoleAsync(user, "Admin")).Succeeded);

            // Act
            var failure = await Record.ExceptionAsync(() => seed.SeedAsync(file, false));

            // Assert. A conflicting role requires owner review. Seeding must leave the account intact.
            if (hasUnexpectedRole)
                Assert.IsType<InvalidOperationException>(failure);
            else
                Assert.Null(failure);

            Assert.Equal(2, await users.Users.CountAsync());
            Assert.True(await users.CheckPasswordAsync(user, password));
            Assert.True(await users.IsInRoleAsync(user, "User"));
            Assert.Equal(hasUnexpectedRole, await users.IsInRoleAsync(user, "Admin"));
            Assert.Equal(hasUnexpectedRole ? 2 : 1, (await users.GetRolesAsync(user)).Count);
        }
        finally
        {
            File.Delete(file);
            directory.Delete();
        }
    }
}
