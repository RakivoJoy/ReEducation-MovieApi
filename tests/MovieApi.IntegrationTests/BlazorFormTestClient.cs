using System;
using Microsoft.AspNetCore.TestHost;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace MovieApi.IntegrationTests;

/// <summary>
/// Builds browser clients and submits forms with the test host's editor and antiforgery state.
/// </summary>
internal static partial class BlazorFormTestClient
{
    internal static HttpClient CreateBrowserClient(
        WebApplicationFactory<Program> app, bool? isEditor, bool handleCookies = false)
    {
        // Synthetic principals have no database security stamp. Real session tests use the unmodified host.
        app = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.PostConfigure<CookieAuthenticationOptions>(Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme,
                options => options.Events.OnValidatePrincipal = _ => Task.CompletedTask)));
        var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = handleCookies
        });

        if (isEditor.HasValue)
        {
            var scheme = Microsoft.AspNetCore.Identity.IdentityConstants.ApplicationScheme;
            var options = app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
            var claims = new List<Claim> { new("name", "Test User"), new("sub", "catalog-test-user") };
            if (isEditor.Value)
            {
                claims.Add(new Claim("permission", "catalog.write"));
                claims.Add(new Claim("permission", "movies.delete"));
                claims.Add(new Claim("permission", "reviews.create"));
                claims.Add(new Claim("permission", "reviews.delete"));
            }

            var identity = new ClaimsIdentity(claims, scheme, "name", "roles");
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), scheme);
            client.DefaultRequestHeaders.Add("Cookie", $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}");
        }

        return client;
    }

    internal static async Task<string> GetFormTokenAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var token = ReadAntiforgeryToken(html);
        KeepResponseCookies(client, response);
        return token;
    }

    // Synthetic sessions manage their own Cookie header. Preserve the signed ticket alongside the CSRF cookie.
    internal static void KeepResponseCookies(HttpClient client, HttpResponseMessage response)
    {
        var cookies = client.DefaultRequestHeaders.GetValues("Cookie").ToList();
        cookies.AddRange(response.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0]));
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies));
    }

    internal static FormUrlEncodedContent AntiforgeryForm(string html) =>
        new([KeyValuePair.Create("__RequestVerificationToken", ReadAntiforgeryToken(html))]);

    internal static string ReadAntiforgeryToken(string html)
    {
        var token = AntiforgeryField().Match(html);
        Assert.True(token.Success, "The rendered form should contain an antiforgery field.");
        return WebUtility.HtmlDecode(token.Groups[1].Value);
    }

    internal static FormUrlEncodedContent MovieForm(string handler, string title, string? token,
        string? rating = null, string[]? genres = null)
    {
        var fields = new Dictionary<string, string>
        {
            ["_handler"] = handler,
            ["Input.Title"] = title,
            ["Input.Year"] = "2024",
            ["Input.Duration"] = "110"
        };
        if (token is not null)
        {
            fields["__RequestVerificationToken"] = token;
        }

        if (rating is not null)
        {
            fields["Input.ContentRating"] = rating;
        }

        return new FormUrlEncodedContent(fields.Concat((genres ?? ["Drama"])
            .Select(name => KeyValuePair.Create("Input.Genres", name))));
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryField();
}
