namespace MovieApi.Security;

/// <summary>
/// Describes the current browser session without exposing account storage or authentication secrets.
/// </summary>
public sealed record CurrentAccount(string UserName, string[] Roles, string[] Permissions);
