using System;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MovieApi.Data;
using MovieApi.Security;

namespace MovieApi.Extensions;

/// <summary>
/// Registers account storage and authentication for the shared browser session.
/// </summary>
internal static class IdentityExtensions
{
    internal static void AddMovieIdentity(this IServiceCollection services)
    {
        var accounts = services.AddIdentityCore<IdentityUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AccountDbContext>();
        accounts.AddSignInManager();
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
        services.AddScoped<AccountRoles>();
        services.AddScoped<AccountProvisioner>();
        services.AddDbContext<AccountDbContext>((services, options) =>
        {
            var configuration = services.GetRequiredService<IConfiguration>();
            options.UseSqlServer(configuration.GetConnectionString("MovieApi"),
                sql => sql.MigrationsHistoryTable("__AccountMigrationsHistory"));
        });
    }
}
