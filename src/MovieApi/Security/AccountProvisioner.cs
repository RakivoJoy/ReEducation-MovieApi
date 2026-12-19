using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;

namespace MovieApi.Security;

/// <summary>
/// Creates fixed accounts from private input only when the owner runs an explicit seed command.
/// Existing credentials and privileges are never reset by provisioning.
/// </summary>
public sealed class AccountProvisioner(AccountDbContext database, AccountRoles roles, UserManager<IdentityUser> users)
{
    public async Task SeedAsync(string file, bool administrator)
    {
        await using var stream = File.OpenRead(file);
        var passwords = await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(stream);
        (string Name, string Role)[] accounts = administrator
            ? [("admin", "Admin")]
            : [("testuser", "User"), ("testmoderator", "Moderator")];

        if (passwords is null || passwords.Count != accounts.Length ||
            passwords.Values.Distinct().Count() != accounts.Length ||
            accounts.Any(account => !passwords.TryGetValue(account.Name, out var value) || string.IsNullOrWhiteSpace(value)))
            throw new InvalidOperationException("Invalid provisioning input.");

        await using var transaction = await database.Database.BeginTransactionAsync();
        await roles.SeedAsync();
        foreach (var (name, role) in accounts)
        {
            var user = await users.FindByNameAsync(name);
            if (user is null)
            {
                user = new IdentityUser(name);
                AccountRoles.Check(await users.CreateAsync(user, passwords[name]));
                AccountRoles.Check(await users.AddToRoleAsync(user, role));
            }
            else if (!(await users.GetRolesAsync(user)).SequenceEqual([role]) ||
                     (await users.GetClaimsAsync(user)).Count != 0 ||
                     !await users.CheckPasswordAsync(user, passwords[name]))
            {
                throw new InvalidOperationException("Existing account differs from provisioning input. Review it privately.");
            }
        }
        await transaction.CommitAsync();
    }
}
