using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies generated OpenAPI documents and Swagger routing.</summary>
public class OpenApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ReviewCreationDocumentsActualSuccessAndErrorResponses()
    {
        // Arrange
        using var client = CreateClient(factory);

        // Act
        using var document = System.Text.Json.JsonDocument.Parse(await client.GetStringAsync("/openapi/v1.json"));
        var responses = document.RootElement.GetProperty("paths").GetProperty("/api/movies/{movieId}/reviews")
            .GetProperty("post").GetProperty("responses");

        // Assert. Swagger previously showed a misleading 200 and an undocumented 401.
        Assert.False(responses.TryGetProperty("200", out _));
        var created = responses.GetProperty("201");
        Assert.True(created.GetProperty("headers").TryGetProperty("Location", out _));
        Assert.True(created.GetProperty("content").TryGetProperty("application/json", out _));
        foreach (var status in new[] { "400", "401", "403", "404", "409" })
            Assert.True(responses.TryGetProperty(status, out _), status);
    }

    [Theory]
    [InlineData("v1")]
    [InlineData("v2")]
    public async Task SwaggerWritesRequireTheSessionAntiforgeryHeader(string version)
    {
        // Arrange
        using var client = CreateClient(factory);

        // Act
        using var document = await client.GetFromJsonAsync<JsonDocument>($"/openapi/{version}.json");

        // Assert. Swagger sends the browser cookie automatically. Each mutation also needs a request token.
        var writes = 0;
        foreach (var route in document!.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in route.Value.EnumerateObject())
            {
                if (operation.Name is not ("post" or "put" or "patch" or "delete"))
                    continue;

                Assert.Contains(operation.Value.GetProperty("parameters").EnumerateArray(),
                    parameter => parameter.GetProperty("name").GetString() == "X-CSRF-TOKEN");
                var responses = operation.Value.GetProperty("responses");
                foreach (var code in new[] { "400", "401", "403" })
                    Assert.True(responses.TryGetProperty(code, out _), code);
                Assert.False(responses.TryGetProperty("200", out _));
                if (responses.TryGetProperty("204", out var empty))
                    Assert.False(empty.TryGetProperty("content", out _));
                writes++;
            }
        }
        Assert.True(writes > 0);
    }

    [Fact]
    public async Task RootRedirectsToSwaggerUiInDevelopment()
    {
        // Arrange: The test host defaults to Development. The client exposes redirects.
        using var client = CreateClient(factory, allowAutoRedirect: false);

        // Act: Request the API root.
        using var response = await client.GetAsync("/");

        // Assert: HTTP 302 and the Location header together describe the redirect.
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        // The null-conditional operator lets a missing Location header produce an assertion failure.
        Assert.Equal("/swagger/index.html", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task SwaggerUiOffersBothOpenApiVersions()
    {
        // Arrange
        using var client = CreateClient(factory, allowAutoRedirect: false);

        // Act
        using var response = await client.GetAsync("/swagger/index.html");
        var script = await client.GetStringAsync("/swagger/index.js");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("/openapi/v1.json", script);
        Assert.Contains("/openapi/v2.json", script);
    }

    [Fact]
    public async Task OpenApiDocumentsDescribeTheMatchingMovieContracts()
    {
        // Arrange
        using var client = CreateClient(factory, allowAutoRedirect: false);

        // Act
        using var v1 = await client.GetFromJsonAsync<JsonDocument>("/openapi/v1.json");
        using var v2 = await client.GetFromJsonAsync<JsonDocument>("/openapi/v2.json");

        // Assert
        var v1Paths = v1!.RootElement.GetProperty("paths");
        var v2Paths = v2!.RootElement.GetProperty("paths");
        Assert.False(v1Paths.TryGetProperty("/api/v2/movies", out _));
        Assert.False(v2Paths.TryGetProperty("/api/v1/movies", out _));
        var v1Movies = v1Paths.GetProperty("/api/v1/movies");
        var v2Movies = v2Paths.GetProperty("/api/v2/movies");

        var v1Read = JsonSchema(v1Movies.GetProperty("get").GetProperty("responses").GetProperty("200"));
        Assert.Equal("array", v1Read.GetProperty("type").GetString());
        var v2Read = ResolveSchema(v2, JsonSchema(v2Movies.GetProperty("get").GetProperty("responses").GetProperty("200")));
        var v2ReadProperties = v2Read.GetProperty("properties");
        Assert.Equal("array", v2ReadProperties.GetProperty("items").GetProperty("type").GetString());
        Assert.True(v2ReadProperties.TryGetProperty("pagination", out _));

        var v1Create = ResolveSchema(v1, JsonSchema(v1Movies.GetProperty("post").GetProperty("requestBody")));
        Assert.True(v1Create.GetProperty("properties").TryGetProperty("year", out _));
        Assert.True(v1Create.GetProperty("properties").TryGetProperty("duration", out _));
        Assert.False(v1Create.GetProperty("properties").TryGetProperty("release", out _));
        var v2Create = ResolveSchema(v2, JsonSchema(v2Movies.GetProperty("post").GetProperty("requestBody")));
        Assert.Contains(v2Create.GetProperty("required").EnumerateArray(), field => field.GetString() == "release");
        var v2CreateProperties = v2Create.GetProperty("properties");
        Assert.False(v2CreateProperties.TryGetProperty("year", out _));
        Assert.False(v2CreateProperties.TryGetProperty("duration", out _));
        var release = ResolveSchema(v2, v2CreateProperties.GetProperty("release"));
        Assert.Contains(release.GetProperty("required").EnumerateArray(), field => field.GetString() == "year");
        Assert.Contains(release.GetProperty("required").EnumerateArray(), field => field.GetString() == "duration");
    }

    private static JsonElement JsonSchema(JsonElement message) =>
        message.GetProperty("content").GetProperty("application/json").GetProperty("schema");

    private static JsonElement ResolveSchema(JsonDocument document, JsonElement schema) =>
        schema.TryGetProperty("$ref", out var reference)
            ? document.RootElement.GetProperty("components").GetProperty("schemas")
                .GetProperty(reference.GetString()!.Split('/')[^1])
            : schema;

    [Fact]
    public async Task OpenApiDescribesWeatherForecastInDevelopment()
    {
        // Arrange: Use the Development test host.
        using var client = CreateClient(factory, allowAutoRedirect: false);

        // Act: GetFromJsonAsync checks for HTTP success and parses the body into a disposable JSON document.
        using var document = await client.GetFromJsonAsync<JsonDocument>("/openapi/v1.json");

        // Assert: OpenAPI lists route templates under paths and HTTP methods under each route.
        Assert.NotNull(document);
        var paths = document.RootElement.GetProperty("paths");
        // The discard (out _) ignores the operation value because this test checks only its presence.
        Assert.True(paths.GetProperty("/WeatherForecast").TryGetProperty("get", out _));
    }

    [Fact]
    public async Task OpenApiIncludesExistingControllerAndDtoXmlComments()
    {
        using var client = CreateClient(factory, allowAutoRedirect: false);

        using var v1 = await client.GetFromJsonAsync<JsonDocument>("/openapi/v1.json");
        using var v2 = await client.GetFromJsonAsync<JsonDocument>("/openapi/v2.json");

        var movieSchema = v1!.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("MovieDto");
        Assert.Equal("A movie catalog summary.", movieSchema.GetProperty("description").GetString());
        var v2List = v2!.RootElement.GetProperty("paths").GetProperty("/api/v2/movies").GetProperty("get");
        Assert.Equal("Lists matching movies with pagination metadata in the response body.",
            v2List.GetProperty("summary").GetString());
    }

    [Fact]
    public async Task OpenApiSeparatesActorAndMovieCastSchemas()
    {
        // Arrange
        using var client = CreateClient(factory, allowAutoRedirect: false);

        // Act
        using var document = await client.GetFromJsonAsync<JsonDocument>("/openapi/v1.json");

        // Assert
        Assert.NotNull(document);
        var schemas = document.RootElement.GetProperty("components").GetProperty("schemas");
        Assert.False(schemas.GetProperty("ActorDto").GetProperty("properties").TryGetProperty("role", out _));
        Assert.True(schemas.GetProperty("MovieCastMemberDto").GetProperty("properties").TryGetProperty("role", out _));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/openapi/v2.json")]
    [InlineData("/swagger/index.html")]
    public async Task DevelopmentRoutesReturnNotFoundInProduction(string path)
    {
        // Arrange: Create a separate factory so the Production environment applies to this host only.
        using var productionFactory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        using var client = CreateClient(productionFactory, allowAutoRedirect: false);

        // Act: Request the route supplied by the current theory case.
        using var response = await client.GetAsync(path);

        // Assert: HTTP 404 confirms the route is unavailable in Production.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
