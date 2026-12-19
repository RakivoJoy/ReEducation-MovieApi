using System.Collections.Generic;
using System.Net.Http;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Microsoft.Extensions.Configuration;

namespace MovieApi.Security;

/// <summary>
/// Describes bearer authentication on local catalog writes without challenging public reads.
/// </summary>
internal sealed class CatalogOpenApi(IConfiguration configuration) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var practice = configuration["AuthMode"] == "Practice";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        if (practice)
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };
        foreach (var (path, item) in document.Paths)
        {
            if (item.Operations is null)
                continue;

            foreach (var (method, operation) in item.Operations)
            {
                if (operation.Responses is not { } responses)
                    continue;

                // MVC advertises text/plain for typed results, but this host only serializes DTOs as JSON.
                foreach (var (status, response) in responses)
                {
                    if (response.Content is not { } formats)
                        continue;

                    formats.Remove("text/plain");
                    if (status.StartsWith('4') && formats.TryGetValue("application/json", out var problem))
                    {
                        formats.Clear();
                        formats["application/problem+json"] = problem;
                    }
                }
                if (responses.ContainsKey("200") || responses.ContainsKey("201"))
                    responses["406"] = new OpenApiResponse { Description = "Unsupported response format." };

                if (responses.TryGetValue("201", out var creation) && creation is OpenApiResponse created && created.Content?.Count > 0)
                    created.Headers = new Dictionary<string, IOpenApiHeader> { ["Location"] = TextHeader("URL of the created resource") };

                if (method == HttpMethod.Get)
                {
                    if (responses.TryGetValue("200", out var result) && result is OpenApiResponse page && operation.Parameters?.Any(parameter => string.Equals(parameter.Name, "pageSize", System.StringComparison.OrdinalIgnoreCase)) == true && context.DocumentName == "v1")
                        page.Headers = new Dictionary<string, IOpenApiHeader> { ["X-Pagination"] = TextHeader("JSON pagination metadata") };
                    continue;
                }


                // The JsonElement body otherwise makes Swagger send application/json and receive 415.
                if (method == HttpMethod.Patch && operation.RequestBody?.Content is { } content &&
                    content.TryGetValue("application/json", out var body))
                {
                    content.Clear();
                    content["application/json-patch+json"] = body;
                }

                if (!practice)
                {
                    responses["401"] = new OpenApiResponse { Description = "Sign in through the catalog." };
                    responses["403"] = new OpenApiResponse { Description = "The account lacks the required permission." };
                    responses.TryAdd("400", new OpenApiResponse { Description = "Invalid antiforgery token." });
                    operation.Parameters ??= [];
                    operation.Parameters.Add(new OpenApiParameter
                    {
                        Name = "X-CSRF-TOKEN",
                        In = ParameterLocation.Header,
                        Required = true,
                        Description = "Sign in at /movies and paste the plain text from GET /api/antiforgery.",
                        Schema = new OpenApiSchema { Type = JsonSchemaType.String }
                    });
                    continue;
                }

                responses["401"] = new OpenApiResponse { Description = "A valid bearer token is required." };
                responses["403"] = new OpenApiResponse { Description = "The token lacks the required permission." };
                operation.Security = [new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document)] = []
                }];
            }
        }
        return Task.CompletedTask;
    }

    private static OpenApiHeader TextHeader(string description) => new()
    {
        Description = description,
        Schema = new OpenApiSchema { Type = JsonSchemaType.String }
    };
}
