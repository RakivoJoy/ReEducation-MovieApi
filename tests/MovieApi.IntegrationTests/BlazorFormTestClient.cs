using System;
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
        var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = handleCookies
        });

        if (isEditor.HasValue)
        {
            var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
            var options = app.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
            var claims = new List<Claim> { new("name", "Test User"), new("sub", "catalog-test-user") };
            if (isEditor.Value)
            {
                claims.Add(new Claim("roles", "Catalog.Editor"));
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
        var cookies = client.DefaultRequestHeaders.GetValues("Cookie").ToList();
        cookies.AddRange(response.Headers.GetValues("Set-Cookie").Select(cookie => cookie.Split(';')[0]));
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", string.Join("; ", cookies));
        return token;
    }

    internal static async Task<HttpResponseMessage> SignInAsLocalEditorAsync(HttpClient client)
    {
        var catalog = await client.GetStringAsync("/movies");
        Assert.Contains("Sign in as local editor", catalog, StringComparison.Ordinal);
        using var form = AntiforgeryForm(catalog);
        return await client.PostAsync("/account/sign-in", form);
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
