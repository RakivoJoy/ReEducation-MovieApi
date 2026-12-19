using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MovieApi.IntegrationTests;

/// <summary>Supplies practice credentials for isolated catalog test hosts.</summary>
internal static class CatalogTestTokens
{
    private const string Issuer = "dotnet-user-jwts";
    private const string Audience = "movie-api";
    private static readonly SymmetricSecurityKey SigningKey = new(RandomNumberGenerator.GetBytes(32));

    internal static void ConfigurePractice(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.UseSetting("AuthMode", "Practice");
        builder.UseSetting("Authentication:Schemes:Practice:SigningKeys:0:Value", System.Convert.ToBase64String(SigningKey.Key));
    }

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
            if (role == "Catalog.Editor" && scope == "Catalog.Write")
                claims["scope"] = new[] { "catalog.write", "reviews.create", "reviews.delete", "movies.delete" };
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
