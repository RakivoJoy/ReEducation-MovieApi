using System;
using Microsoft.AspNetCore;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using OpenIddict.Server.AspNetCore;
using System.Threading.Tasks;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;
using Microsoft.Extensions.DependencyInjection;

namespace MovieApi.Security;

/// <summary>
/// Configures the Development authorization server and local JWT validation for the movie API.
/// Ephemeral credentials invalidate outstanding tokens on restart.
/// </summary>
public static class LocalIssuer
{
    internal static void AddLocalIssuer(this IServiceCollection services)
    {
        services.AddOpenIddict()
            .AddCore(options => options.UseEntityFrameworkCore().UseDbContext<AccountDbContext>())
            .AddServer(options =>
            {
                options.SetAuthorizationEndpointUris("/connect/authorize");
                options.SetTokenEndpointUris("/connect/token");
                options.AllowAuthorizationCodeFlow().RequireProofKeyForCodeExchange();
                options.RegisterScopes("movie-api");
                options.SetAccessTokenLifetime(TimeSpan.FromMinutes(5));
                options.AddEphemeralEncryptionKey().AddEphemeralSigningKey();
                options.DisableAccessTokenEncryption();
                options.UseAspNetCore().EnableAuthorizationEndpointPassthrough().EnableTokenEndpointPassthrough();
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();
                options.Configure(configuration => configuration.TokenValidationParameters.ClockSkew = TimeSpan.Zero);
                options.AddAudiences("movie-api");
                options.UseAspNetCore();
            });
    }

    internal static void MapLocalIssuer(this WebApplication app)
    {
        app.MapGet("/connect/authorize", (HttpContext context, UserManager<IdentityUser> users) =>
            IssueAsync(context, users, exchange: false)).RequireAuthorization().ExcludeFromDescription();
        app.MapPost("/connect/token", (HttpContext context, UserManager<IdentityUser> users) =>
            IssueAsync(context, users, exchange: true)).ExcludeFromDescription();
    }

    private static async Task<IResult> IssueAsync(HttpContext context, UserManager<IdentityUser> users, bool exchange)
    {
        const string server = OpenIddictServerAspNetCoreDefaults.AuthenticationScheme;
        var request = context.GetOpenIddictServerRequest()!;
        // The authorization code, never a browser cookie, identifies the subject at the token endpoint.
        var user = exchange
            ? await users.FindByIdAsync((await context.AuthenticateAsync(server)).Principal!.GetClaim(Claims.Subject)!)
            : await users.GetUserAsync(context.User);
        if (user is null || await users.IsLockedOutAsync(user) || (!exchange && !request.HasScope("movie-api")))
            return Results.Forbid(authenticationSchemes: [server]);

        var signIn = context.RequestServices.GetRequiredService<SignInManager<IdentityUser>>();
        var account = await signIn.CreateUserPrincipalAsync(user);
        var identity = new ClaimsIdentity(server, Claims.Name, Claims.Role);
        identity.SetClaim(Claims.Subject, user.Id);
        foreach (var claim in account.Claims.Where(c => c.Type is "permission" or ClaimTypes.Role))
        {
            var type = claim.Type == ClaimTypes.Role ? Claims.Role : claim.Type;
            identity.AddClaim(new Claim(type, claim.Value).SetDestinations(Destinations.AccessToken));
        }

        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes("movie-api");
        principal.SetResources("movie-api");
        return Results.SignIn(principal, authenticationScheme: server);
    }

    public static async Task RegisterSwaggerAsync(IServiceProvider services)
    {
        var clients = services.GetRequiredService<IOpenIddictApplicationManager>();
        if (await clients.FindByClientIdAsync("swagger") is not null)
            return;

        await clients.CreateAsync(new OpenIddictApplicationDescriptor
        {
            ClientId = "swagger",
            ClientType = ClientTypes.Public,
            RedirectUris = { new Uri("https://localhost:7062/swagger/oauth2-redirect.html") },
            Permissions =
            {
                Permissions.Endpoints.Authorization, Permissions.Endpoints.Token,
                Permissions.GrantTypes.AuthorizationCode, Permissions.ResponseTypes.Code,
                Permissions.Prefixes.Scope + "movie-api"
            }
        });
    }
}
