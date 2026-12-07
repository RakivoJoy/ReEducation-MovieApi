using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;

namespace MovieApi.Security;

/// <summary>
/// Defines the opt-in local editor session used by the development browser sign-in.
/// </summary>
internal sealed class DevelopmentEditorSignIn(bool enabled)
{
    internal const string TicketMarker = ".MovieApi.DevelopmentEditor";

    internal bool Enabled { get; } = enabled;

    internal static IResult CreateSignInResult()
    {
        Claim[] claims =
        [
            new("sub", "local-catalog-editor"),
            new("name", "Local catalog editor"),
            new("roles", CatalogAuthorization.EditorRole)
        ];
        var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, scheme, "name", "roles"));
        var properties = new AuthenticationProperties { RedirectUri = "/movies" };
        properties.Items[TicketMarker] = "true";
        return Results.SignIn(principal, properties, scheme);
    }
}
