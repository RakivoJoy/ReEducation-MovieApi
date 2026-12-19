using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace MovieApi.Security;

/// <summary>
/// Signs in through the Identity application cookie and resumes only a local authorization request.
/// </summary>
internal static class LocalSignIn
{
    internal static void MapLocalSignIn(this WebApplication app)
    {
        app.MapGet("/account/sign-in", () => Results.Redirect("/account/login")).ExcludeFromDescription();
        app.MapPost("/account/sign-in", async (HttpContext context, IAntiforgery antiforgery,
            SignInManager<IdentityUser> signIn) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
                return Results.BadRequest();

            var form = await context.Request.ReadFormAsync(context.RequestAborted);
            if (string.IsNullOrWhiteSpace(form["username"]) || string.IsNullOrEmpty(form["password"]))
                return Results.BadRequest();

            var target = form["returnUrl"].ToString();
            if (!target.StartsWith("/connect/authorize?", StringComparison.Ordinal))
                target = "/movies";

            var result = await signIn.PasswordSignInAsync(form["username"].ToString(),
                form["password"].ToString(), isPersistent: false, lockoutOnFailure: true);
            return result.Succeeded
                ? Results.LocalRedirect(target)
                : Results.Redirect(QueryHelpers.AddQueryString("/account/login?failed=true", "returnUrl", target));
        }).ExcludeFromDescription();
    }
}
