using System.Net.Http;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies catalog API validation and bearer editor authorization.</summary>
public class CatalogAuthorizationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    // TODO: Remove Skip when the catalog write actions require the ApiCatalogEditor policy again.
    [Theory(Skip = "Bearer authorization is disabled for classroom API writes.")]
    [InlineData("POST", "/api/movies")]
    [InlineData("PUT", "/api/movies/1")]
    [InlineData("DELETE", "/api/movies/1")]
    [InlineData("POST", "/api/actors")]
    [InlineData("PUT", "/api/actors/1")]
    [InlineData("POST", "/api/movies/1/actors/2")]
    [InlineData("POST", "/api/movies/1/reviews")]
    [InlineData("DELETE", "/api/reviews/1")]
    public async Task CatalogWriteRejectsRequestsWithoutABearerToken(string method, string uri)
    {
        // Arrange
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), uri);

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, header => header.Scheme == "Bearer");
    }

    // TODO: Remove Skip when the catalog write actions require the ApiCatalogEditor policy again.
    [Theory(Skip = "Bearer authorization is disabled for classroom API writes.")]
    [InlineData(null, "Catalog.Editor", false, HttpStatusCode.Forbidden)]
    [InlineData("Catalog.Read Catalog.Write.All", "Catalog.Editor", false, HttpStatusCode.Forbidden)]
    [InlineData("Catalog.Write", null, false, HttpStatusCode.Forbidden)]
    [InlineData("Catalog.Write", "Catalog.Editor", true, HttpStatusCode.Unauthorized)]
    [InlineData("Catalog.Read Catalog.Write", "Catalog.Editor", false, HttpStatusCode.BadRequest)]
    public async Task MovieWriteRequiresExpectedAudienceScopeAndRole(
        string? scope, string? role, bool wrongAudience, HttpStatusCode expectedStatus)
    {
        // Arrange. An invalid movie gives 400 only after authorization allows the controller action.
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(CatalogTestTokens.ConfigureBearer));
        using var client = CreateClient(app);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            CatalogTestTokens.Create(scope, role, wrongAudience));

        // Act
        using var response = await client.PostAsJsonAsync(MoviesRoute, new { title = "" });

        // Assert
        Assert.Equal(expectedStatus, response.StatusCode);
        if (expectedStatus == HttpStatusCode.BadRequest)
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Theory]
    [InlineData("POST", "/api/movies")]
    [InlineData("PUT", "/api/movies/1")]
    [InlineData("POST", "/api/actors")]
    [InlineData("PUT", "/api/actors/1")]
    [InlineData("POST", "/api/movies/1/actors/2")]
    [InlineData("POST", "/api/movies/1/reviews")]
    public async Task AnonymousCatalogWritesStillValidateInput(string method, string uri)
    {
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), uri)
        {
            Content = JsonContent.Create(new { })
        };

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
