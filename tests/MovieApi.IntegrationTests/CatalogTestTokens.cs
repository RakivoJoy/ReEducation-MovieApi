using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MovieApi.IntegrationTests;

internal static class CatalogTestTokens
{
    private const string Issuer = "https://issuer.example.test/";
    private const string Audience = "movie-api-integration-tests";
    private static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

    internal static void ConfigureBearer(IServiceCollection services) =>
        services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            // Use the real bearer handler with a test-only signing key and no network discovery.
            options.Authority = null;
            options.Audience = Audience;
            options.TokenValidationParameters.ValidIssuer = Issuer;
            options.TokenValidationParameters.IssuerSigningKey = SigningKey;
        });

    internal static string Create(string? scope = "Catalog.Write", string? role = "Catalog.Editor",
        bool wrongAudience = false)
    {
        var claims = new Dictionary<string, object>();
        if (scope is not null)
        {
            claims["scp"] = scope;
        }

        if (role is not null)
        {
            claims["roles"] = role;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = wrongAudience ? "another-api" : Audience,
            Claims = claims,
            SigningCredentials = new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256)
        });
    }
}
