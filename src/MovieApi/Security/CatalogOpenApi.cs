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
internal sealed class CatalogOpenApi : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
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
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                }];
            }
        }
        return Task.CompletedTask;
    }
}
