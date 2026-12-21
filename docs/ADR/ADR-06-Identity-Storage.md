# ADR 06 Local Identity storage

The local issuer decision was superseded by [ADR 07](ADR-07-Identity-Sessions.md). The Identity storage decision remains in effect.

## Context

The classroom exercise needs persistent local accounts and a private administrator. Existing SQL Server catalogs already have a migration history and may contain movie data.

## Decision

Use ASP.NET Core Identity managers and a separate AccountDbContext in the same SQL Server database. Keep account tables under the auth schema and migration records in __AccountMigrationsHistory. Select the context explicitly in EF commands. Use an isolated database for the [Identity demo](../guides/demo-accounts.md).

Follow the [private account setup](../guides/demo-accounts.md). Seed role permissions cumulatively. Check the resulting principal for the requested permission at the endpoint. Reject unexpected grants during setup so a privileged role cannot silently become a teacher role.

### Local issuer (superseded by ADR 07)

The developer approved OpenIddict authorization code flow with PKCE. Swagger UI is a public client with a fixed HTTPS loopback callback. Blazor authenticates through a server-side Identity sign-in and protected cookie. Only the local issuer can exchange the authorization code for a short-lived access token intended for the movie API. Keep passwords out of Swagger and browser token storage out of Blazor. Restrict this issuer to the isolated Development exercise until production key storage and client registration are reviewed.

## Consequences

The catalog model stays independent of Identity. A second migration stream must be applied and backed up. For rollback, stop local sign-ins and restore the previous authentication configuration. Preserve the account tables for recovery. To retire the schema, back up accounts first and review a reverse AccountDbContext migration script down to migration 0 before applying it. Never roll back MovieDbContext to remove accounts.
