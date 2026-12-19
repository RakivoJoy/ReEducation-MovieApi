using System;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace MovieApi.Security;

/// <summary>
/// Describes bearer authentication on local catalog writes without challenging public reads.
/// </summary>
internal sealed class CatalogOpenApi(IConfiguration configuration) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        var identity = configuration["AuthMode"] == "Identity";
        var scheme = identity ? "LocalLogin" : "Bearer";
        document.Components.SecuritySchemes[scheme] = identity ? new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new OpenApiOAuthFlows
            {
                AuthorizationCode = new OpenApiOAuthFlow
                {
                    AuthorizationUrl = new Uri("/connect/authorize", UriKind.Relative),
                    TokenUrl = new Uri("/connect/token", UriKind.Relative),
                    Scopes = new Dictionary<string, string> { ["movie-api"] = "Use your catalog permissions" }
                }
            }
        } : new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };
        foreach (var (path, item) in document.Paths)
        {
            if (!path.StartsWith("/api/", System.StringComparison.OrdinalIgnoreCase) || item.Operations is null)
                continue;

            foreach (var (method, operation) in item.Operations)
            {
                if (method == HttpMethod.Get)
                    continue;

                // The JsonElement body otherwise makes Swagger send application/json and receive 415.
                if (method == HttpMethod.Patch && operation.RequestBody?.Content is { } content &&
                    content.TryGetValue("application/json", out var body))
                {
                    content.Clear();
                    content["application/json-patch+json"] = body;
                }

                operation.Security = [new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(scheme, document)] = identity ? ["movie-api"] : []
                }];
            }
        }
        return Task.CompletedTask;
    }
}
