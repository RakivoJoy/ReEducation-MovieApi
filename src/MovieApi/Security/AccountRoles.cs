using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;

namespace MovieApi.Security;

/// <summary>
/// Seeds the three catalog roles with explicit, cumulative permission grants.
/// </summary>
public sealed class AccountRoles(RoleManager<IdentityRole> roles)
{
    public async Task SeedAsync()
    {
        string[] user = [CatalogAuthorization.CreateReview];
        string[] moderator = [.. user, CatalogAuthorization.DeleteReview, CatalogAuthorization.Write];
        await EnsureAsync("User", user);
        await EnsureAsync("Moderator", moderator);
        await EnsureAsync("Admin", [.. moderator, CatalogAuthorization.DeleteMovie]);
    }

    private async Task EnsureAsync(string name, string[] permissions)
    {
        var role = await roles.FindByNameAsync(name);
        if (role is null)
        {
            role = new IdentityRole(name);
            Check(await roles.CreateAsync(role));
        }

        var existing = (await roles.GetClaimsAsync(role)).Where(c => c.Type == CatalogAuthorization.PermissionClaim)
            .Select(c => c.Value).ToArray();
        if (existing.Except(permissions).Any() || existing.Distinct().Count() != existing.Length)
            throw new InvalidOperationException($"Review unexpected permission grants on {name}.");

        foreach (var permission in permissions.Except(existing))
            Check(await roles.AddClaimAsync(role, new Claim(CatalogAuthorization.PermissionClaim, permission)));
    }

    internal static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Code)));
    }
}
