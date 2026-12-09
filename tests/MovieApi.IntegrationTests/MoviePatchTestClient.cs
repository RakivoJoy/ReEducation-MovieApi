using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using static MovieApi.IntegrationTests.MovieApiTestHost;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Sends movie PATCH requests and checks their Problem Details responses.
/// </summary>
internal static class MoviePatchTestClient
{
    internal static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
    }

    internal static async Task<HttpResponseMessage> SendPatchAsync(
        HttpClient client, int movieId, string body, string mediaType = "application/json-patch+json",
        CancellationToken cancellationToken = default)
    {
        using var content = new StringContent(body, Encoding.UTF8, mediaType);
        return await client.PatchAsync($"{MoviesRoute}/{movieId}", content, cancellationToken);
    }
}
