# Who can assign a cast role?

A Moderator can add an actor to a movie but cannot delete the movie. Both actions use the same Identity session. They require different permission claims.

## How does a Blazor login reach Swagger?

```mermaid
sequenceDiagram
    participant Browser
    participant Host as MovieApi
    Browser->>Host: Submit login form
    Host-->>Browser: Set Identity cookie
    Browser->>Host: GET /api/antiforgery
    Host-->>Browser: Request token and cookie
    Browser->>Host: Cast POST with X-CSRF-TOKEN
```

Blazor and Swagger share an origin. The browser sends the HttpOnly session cookie automatically. A Blazor form carries the request token in a hidden field. In [Swagger](../guides/demo-accounts.md), supply the token in the header so the server can check it against the antiforgery cookie.

## Where can the POST stop?

```mermaid
flowchart TD
    A{Valid session?} -->|No| U[401]
    A -->|Yes| P{catalog.write?}
    P -->|No| F[403]
    P -->|Yes| T{Valid token pair?}
    T -->|No| R[400]
    T -->|Yes| C[MoviesController]
```

[Program.cs](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi/Program.cs) runs authentication and authorization before the API antiforgery check. A User gets 403 even if the token is missing. A Moderator with the same missing token gets 400. Passing all three checks still leaves input validation and [the cast limit](cast-assignment-sequence.md).

[CatalogPermissions](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi/Security/CatalogPermissions.cs) requires an authenticated principal and a matching `permission` claim. [CatalogAuthorization](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Presentation/Security/CatalogAuthorization.cs) names the policies. Movie deletion requires `movies.delete`, which only Admin receives in the demo.

## Where does the permission come from?

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : holds
    AspNetRoles ||--o{ AspNetUserRoles : links
    AspNetRoles ||..o{ AspNetRoleClaims : grants
```

In the [account model](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi/Security/Migrations/AccountDbContextModelSnapshot.cs), the pair `(UserId, RoleId)` records membership. [AccountRoles](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi/Security/AccountRoles.cs) grants Moderator the claim `permission = catalog.write` alongside review creation and deletion.

AccountDbContext owns the `auth` schema. MovieDbContext owns the [catalog](database-erd.md). They share a SQL Server database and keep [separate migration histories](../ADR/ADR-06-Identity-Storage.md).

[IdentityExtensions](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi/Extensions/IdentityExtensions.cs) sets the security stamp validation interval to zero. Refreshing the principal on authenticated requests adds database reads but makes role removal effective on the next request. In [RoleRemovalChangesBrowserAndApiPermissions](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/tests/MovieApi.IntegrationTests/IdentityLoginTests.cs), the existing session gets 403 on both an edit page and a review POST.

[Why share the session?](../ADR/ADR-07-Identity-Sessions.md) · [Try the role comparison](../guides/teacher-demo.md)
