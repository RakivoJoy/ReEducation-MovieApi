using System.Threading.Tasks;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

namespace MovieApi.Security;

/// <summary>
/// Signs in through the Identity application cookie with a fixed return path.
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

            var result = await signIn.PasswordSignInAsync(form["username"].ToString(),
                form["password"].ToString(), isPersistent: false, lockoutOnFailure: true);
            return result.Succeeded
                ? Results.Redirect("/movies")
                : Results.Redirect("/account/login?failed=true");
        }).ExcludeFromDescription();
    }
}
