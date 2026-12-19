using System;
using Microsoft.Extensions.DependencyInjection;

namespace MovieApi.Security;

/// <summary>
/// Configures the Development authorization server and local JWT validation for the movie API.
/// Ephemeral credentials invalidate outstanding tokens on restart.
/// </summary>
internal static class LocalIssuer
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
                options.AddAudiences("movie-api");
                options.UseAspNetCore();
            });
    }
}
