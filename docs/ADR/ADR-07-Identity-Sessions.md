# ADR 07 Shared Identity browser sessions

## Context

The [earlier design](ADR-06-Identity-Storage.md) combined Identity cookies for Blazor with an OAuth issuer for Swagger. Users could sign out in one client and still have a valid token in another. The current exercise targets a single same-origin web application.

## Decision

Use the ASP.NET Core Identity application cookie for Blazor and HTTP API requests. Verify permissions on the server. Protect changes with an antiforgery request token paired with the browser's antiforgery cookie. The browser sends the authentication cookie automatically. GET /api/me exposes only the current username, roles and effective permissions.

## Consequences

Blazor and Swagger share a login. Signing out clears that browser's authentication cookie. Identity refreshes grants on each request, which adds database work. Separate clients or origins need their own design review. No external tenant, authorization server or browser token storage is required.

Migration 20261219204957 transfers the four issuer tables into the retired schema. Previous migrations remain reproducible and can create those empty tables on fresh databases. No account data is dropped. Before rollback stop the app, back up the target database and review a reverse AccountDbContext script to 20261219191717_AddAuthorizationCodes. Apply it only to the intended database before running the older combined host. Keep removal of retired data separately approved.

[Follow a protected request](../architecture/identity.md) or see [Identity demo and verification](../guides/demo-accounts.md).
