using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>Verifies that anonymous catalog requests reach API validation.</summary>
public class CatalogAuthorizationTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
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
