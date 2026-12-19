using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Verifies that every catalog mutation challenges an anonymous client before model binding.
/// </summary>
public class CatalogAuthorizationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public void EveryApiWriteRequiresOneNamedPolicy()
    {
        // Arrange — inspect the published routes so new API versions are covered automatically.
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints;

        // Act
        var writes = endpoints.OfType<RouteEndpoint>()
            .Where(route => route.RoutePattern.RawText?.TrimStart('/').StartsWith("api/", StringComparison.OrdinalIgnoreCase) == true)
            .Where(route => route.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods
                .Any(method => method is not ("GET" or "HEAD" or "OPTIONS")) == true)
            .ToArray();

        // Assert — anonymous metadata would bypass even a valid permission policy.
        Assert.NotEmpty(writes);
        foreach (var route in writes)
        {
            Assert.Null(route.Metadata.GetMetadata<IAllowAnonymous>());
            var policy = Assert.Single(route.Metadata.GetOrderedMetadata<IAuthorizeData>());
            Assert.False(string.IsNullOrWhiteSpace(policy.Policy), route.DisplayName);
        }
    }

    [Theory]
    [InlineData("POST", "/api/v1/movies")]
    [InlineData("POST", "/api/v2/movies")]
    [InlineData("POST", "/api/movies")]
    [InlineData("PUT", "/api/movies/1")]
    [InlineData("DELETE", "/api/movies/1")]
    [InlineData("POST", "/api/actors")]
    [InlineData("PUT", "/api/actors/1")]
    [InlineData("POST", "/api/movies/1/actors/2")]
    [InlineData("POST", "/api/movies/1/reviews")]
    [InlineData("DELETE", "/api/reviews/1")]
    public async Task CatalogWriteRejectsRequestsWithoutCredentials(string method, string uri)
    {
        // Arrange
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), uri);

        // Act
        using var response = await client.SendAsync(request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }
}
