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
    internal const string Write = "catalog.write";
    internal const string DeleteMovie = "movies.delete";
    internal const string CreateReview = "reviews.create";
    internal const string DeleteReview = "reviews.delete";

    internal static void AddPermissions(this AuthorizationBuilder authorization, string scheme)
    {
        foreach (var permission in new[] { Write, DeleteMovie, CreateReview, DeleteReview })
        {
            authorization.AddPolicy(permission, policy => policy.AddAuthenticationSchemes(scheme)
                .RequireAuthenticatedUser().RequireClaim("permission", permission));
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
                ("Reviews", true) => DeleteReview,
                ("Reviews", false) => CreateReview,
                ("Movies", true) => DeleteMovie,
                _ => Write
            };
            endpoint.Metadata.Add(new AuthorizeAttribute(permission));
        });
    }
}
