using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace MovieApi.Security;

/// <summary>
/// Registers the claims required by catalog write policies.
/// </summary>
internal static class CatalogPermissions
{
    internal static void AddPermissions(this AuthorizationBuilder authorization, string scheme)
    {
        foreach (var permission in new[] { CatalogAuthorization.Write, CatalogAuthorization.DeleteMovie, CatalogAuthorization.CreateReview, CatalogAuthorization.DeleteReview })
        {
            authorization.AddPolicy(permission, policy => policy.AddAuthenticationSchemes(scheme)
                .RequireAuthenticatedUser().RequireClaim(CatalogAuthorization.PermissionClaim, permission));
        }
    }
}
