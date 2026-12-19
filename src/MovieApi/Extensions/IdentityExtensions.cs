using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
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
        AddSession(services);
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

    private static void AddSession(IServiceCollection services)
    {
        var cookieScheme = IdentityConstants.ApplicationScheme;
        var authentication = services.AddAuthentication(cookieScheme);
        authentication.AddCookie(cookieScheme, options =>
        {
            options.Cookie.Name = "__Host-MovieApiIdentity";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.Path = "/";
            options.LoginPath = "/account/login";
            options.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
            options.Events.OnRedirectToLogin = context =>
            {
                if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/movies/cast/actors"))
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                else
                    context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return context.Request.Path.StartsWithSegments("/api")
                    ? Task.CompletedTask
                    : context.Response.WriteAsync("Permission denied.");
            };
        });

        services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");

        var authorization = services.AddAuthorizationBuilder();
        foreach (var policyName in new[] { CatalogAuthorization.BrowserEditorPolicy, "BrowserDeleteMovie" })
        {
            authorization.AddPolicy(policyName, policy =>
            {
                policy.AddAuthenticationSchemes(cookieScheme).RequireAuthenticatedUser();
                policy.RequireClaim(CatalogAuthorization.PermissionClaim, policyName == "BrowserDeleteMovie"
                    ? CatalogAuthorization.DeleteMovie : CatalogAuthorization.Write);
            });
        }

        authorization.AddPermissions(cookieScheme);
    }
}
