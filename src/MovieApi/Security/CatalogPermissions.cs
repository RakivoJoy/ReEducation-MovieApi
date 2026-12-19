using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace MovieApi.Security;

/// <summary>
/// Defines local write permissions and applies them to versioned and legacy catalog routes.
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

    internal static void RequireCatalogPermissions(this ControllerActionEndpointConventionBuilder controllers)
    {
        controllers.Add(endpoint =>
        {
            var action = endpoint.Metadata.OfType<ControllerActionDescriptor>().Single();
            var methods = endpoint.Metadata.OfType<HttpMethodMetadata>().LastOrDefault()?.HttpMethods;
            if (action.ControllerName is not ("Movies" or "Actors" or "Reviews") ||
                methods is null || methods.All(HttpMethods.IsGet))
                return;

            var permission = (action.ControllerName, methods.Contains("DELETE")) switch
            {
                ("Reviews", true) => CatalogAuthorization.DeleteReview,
                ("Reviews", false) => CatalogAuthorization.CreateReview,
                ("Movies", true) => CatalogAuthorization.DeleteMovie,
                _ => CatalogAuthorization.Write
            };
            endpoint.Metadata.Add(new AuthorizeAttribute(permission));
        });
    }
}
