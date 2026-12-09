using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using MovieApi.Models;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

// The primary constructor receives the class fixture that xUnit creates and shares across these tests.
// WebApplicationFactory locates the API entry point through the Program assembly and hosts it in memory.
/// <summary>Verifies the sample endpoint, OpenAPI document, and Swagger routing.</summary>
public class ApiTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task WeatherForecastReturnsFiveForecastsWithoutAuthentication()
    {
        // Arrange: Create an HTTP client without credentials. Using declarations dispose resources at scope exit.
        using var client = CreateClient(factory);

        // Act: Send the request through the real ASP.NET Core routing and middleware pipeline.
        using var response = await client.GetAsync("/WeatherForecast");

        // Assert: Check HTTP 200 before deserializing the response body into the forecast DTO array.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var forecasts = await response.Content.ReadFromJsonAsync<WeatherForecast[]>();
        Assert.NotNull(forecasts);
        Assert.Equal(5, forecasts.Length);
        // Assert each randomly generated forecast has a summary without depending on its exact value.
        Assert.All(forecasts, forecast => Assert.False(string.IsNullOrWhiteSpace(forecast.Summary)));
    }

    [Fact]
    public async Task RootRedirectsToSwaggerUiInDevelopment()
    {
        // Arrange: The test host defaults to Development. The client exposes redirects.
        using var client = CreateClient(factory);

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
        using var client = CreateClient(factory);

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
        using var client = CreateClient(factory);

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
        using var client = CreateClient(factory);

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
        using var client = CreateClient(factory);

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
        using var client = CreateClient(factory);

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
        using var client = CreateClient(productionFactory);

        // Act: Request the route supplied by the current theory case.
        using var response = await client.GetAsync(path);

        // Assert: HTTP 404 confirms the route is unavailable in Production.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task WeatherForecastRejectsAnUnsupportedResponseFormat()
    {
        using var client = CreateClient(factory);
        client.DefaultRequestHeaders.Accept.ParseAdd("application/xml");

        using var response = await client.GetAsync("/WeatherForecast");

        Assert.Equal(HttpStatusCode.NotAcceptable, response.StatusCode);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> app)
    {
        return app.CreateClient(new WebApplicationFactoryClientOptions
        {
            // Use the HTTPS scheme so the middleware sees a secure request in the in-memory host.
            BaseAddress = new Uri("https://localhost"),
            // Keep the initial response so the test can inspect its status code and Location header.
            AllowAutoRedirect = false
        });
    }
}

/// <summary>Verifies validation and failure responses from the catalog API.</summary>
public class ApiErrorTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("POST", "/api/actors", """{"name":"","birthYear":0}""", "Name", "BirthYear")]
    [InlineData("PUT", "/api/actors/1", """{"name":"","birthYear":0}""", "Name", "BirthYear")]
    [InlineData("POST", "/api/movies/1/reviews", """{"reviewerName":"","rating":6}""", "ReviewerName", "Rating")]
    public async Task InvalidRequestsReturnValidationErrors(
        string method, string path, string json, string requiredField, string rangeField)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateEditorApiClient(app);
        using var request = new HttpRequestMessage(new HttpMethod(method), path)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty(requiredField, out _));
        Assert.True(errors.TryGetProperty(rangeField, out _));
    }

    [Theory]
    [InlineData("/api/movies/1")]
    [InlineData("/api/movies/1/reviews")]
    [InlineData("/api/actors/1")]
    public async Task GetMissingResourceReturnsNotFound(string path)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        using var app = await CreateAppAsync(factory, testDatabase);
        using var client = CreateClient(app);

        // Act
        using var response = await client.GetAsync(path);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PostMapsSqlServerConstraintFailuresAfterAConcurrentWrite(bool assigningCast)
    {
        // Arrange
        await using var testDatabase = new SqlServerTestDatabase();
        await using var database = testDatabase.CreateContext();
        await database.Database.MigrateAsync();
        var movie = new Movie { Title = "Arrival", Year = 2016, Genres = { await FindGenreAsync(database, "Science fiction") }, Duration = 116 };
        var actor = new Actor { Name = "Amy Adams", BirthYear = 1974 };
        // Race the lookup with a cast insert or movie delete. SQL Server must reject the losing write
        // with a duplicate key or a missing foreign key, respectively.
        var concurrentWrite = new BeforeSave(async cancellationToken =>
        {
            if (assigningCast)
            {
                database.MovieActors.Add(new MovieActor { MovieId = movie.Id, ActorId = actor.Id, Role = "First role" });
                await database.SaveChangesAsync(cancellationToken);
            }
            else
            {
                await database.Movies.Where(item => item.Id == movie.Id).ExecuteDeleteAsync(cancellationToken);
            }
        });
        using var app = await CreateAppAsync(factory, testDatabase, concurrentWrite);
        database.AddRange(movie, actor);
        await database.SaveChangesAsync();
        using var client = CreateEditorApiClient(app);

        // Act
        using var response = assigningCast
            ? await client.PostAsJsonAsync($"{MoviesRoute}/{movie.Id}/actors/{actor.Id}", new { Role = "Second role" })
            : await client.PostAsJsonAsync($"{MoviesRoute}/{movie.Id}/reviews", new { ReviewerName = "Alex", Comment = "Review", Rating = 5 });

        // Assert
        Assert.Equal(assigningCast ? HttpStatusCode.Conflict : HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)response.StatusCode, problem.GetProperty("status").GetInt32());
        if (assigningCast)
        {
            Assert.Equal("This actor already has a role for this movie.", problem.GetProperty("detail").GetString());
            var link = Assert.Single(await database.MovieActors.AsNoTracking()
                .Where(item => item.MovieId == movie.Id && item.ActorId == actor.Id)
                .ToListAsync());
            Assert.Equal("First role", link.Role);
        }
    }
}
