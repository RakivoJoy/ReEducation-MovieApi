# Historical JWT exercise

The current application uses [Identity cookies](demo-accounts.md). [PR 46](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/46) preserves the separate JWT implementation. Use the [tested teacher guide](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/58d74d989fdd3cbb8e69ade85094c4169fe1a68b/docs/guides/local-jwt.md) from that snapshot.

```powershell
git fetch origin
git worktree add --detach ../MovieApi-jwt 58d74d989fdd3cbb8e69ade85094c4169fe1a68b
Set-Location ../MovieApi-jwt
dotnet tool restore
dotnet test -c Release
```

Run only one host at a time and keep the practice catalog separate from the Identity demo.

## How Practice mode authorizes a write

Trace [Program](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/58d74d9/src/MovieApi/Program.cs) and [CatalogPermissions](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/58d74d9/src/MovieApi/Security/CatalogPermissions.cs) at the teacher snapshot. The SDK issues the token locally. Swagger sends it on requests after authorization. MovieApi reads the signing key from configuration. The role label alone cannot satisfy the permission check.

```mermaid
flowchart TD
    SDK[dotnet user-jwts] -->|issues token| UI[Swagger UI]
    SDK -->|stores signing key| Secrets[User secrets]
    Secrets -->|configuration| Handler[JWT bearer handler]
    UI -->|Authorization header| Handler
    Handler -->|validated scopes| Claims[Permission claims]
    CatalogPermissions -->|assigns endpoint policy| Policy[Authorization]
    Claims --> Policy
    Policy -->|allowed| MoviesController
```

```mermaid
sequenceDiagram
    participant UI as Swagger UI
    participant API as MovieApi
    participant Action as MoviesController
    UI->>API: PATCH movie duration
    alt Missing, invalid or expired bearer token
        API-->>UI: 401
    else Valid token without catalog.write
        API-->>UI: 403
    else Valid token with catalog.write
        API->>Action: Apply valid patch to existing movie
        Action-->>UI: 204 after save
        UI->>API: GET the same movie
        API-->>UI: 200 with updated duration
    end
```

Compare [the shared Identity session](demo-accounts.md) with this flow. In the historical exercise the API validates each presented token without loading an Identity user.
