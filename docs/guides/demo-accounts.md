# Local demo accounts

For a demonstration, start with the [read-only role comparison](teacher-demo.md). The `identity-demo` profile targets `MovieApiAuthDemo` on local SQL Server. The [standard setup](local-development.md) uses `MovieApiDev` and does not provision these accounts.

Use Windows PowerShell from the repository root. The [account store](../ADR/ADR-06-Identity-Storage.md) is separate from the catalog model. Keep this disposable SQL Server database on your machine.

## Private inputs

Open `%LOCALAPPDATA%\MovieApi\Provisioning` in Explorer. Only the owner should have access. On another machine create the directory, disable inherited permissions and grant only your account full control **before** creating any files. Use a password manager to generate different long random passwords including upper and lower case, digits and punctuation.

- In `teachers.json`, use one JSON object with the keys `testuser` and `testmoderator` and corresponding password strings. Share only the intended demo credentials privately.
- In `admin.json`, use one JSON object with the single key `admin` and a private password. Never distribute this file.

## Provision

Use the .NET 10 SDK and a Windows account that can create the demo database. Run the first command for teachers. The second is optional and reserved for the owner.

```powershell
dotnet run --project src/MovieApi --launch-profile identity-demo -- --Provision teachers
dotnet run --project src/MovieApi --launch-profile identity-demo -- --Provision admin
```

Each command applies account migrations and exits. Success returns exit code 0. Repeat runs check existing passwords and grants. Missing files, mismatches and invalid roles must stop setup. Resolve mismatches privately. Keep passwords out of command arguments, screenshots, logs and Git.

## Start the demo

Startup applies catalog migrations and seeds an empty catalog. Provisioning handles the separate account schema.

```powershell
dotnet run --project src/MovieApi --launch-profile identity-demo
```

For read-only verification, follow the [teacher demo](teacher-demo.md) and stop there.

## Verify a Swagger write

1. Open [the catalog](https://localhost:7062/movies) and [Swagger UI](https://localhost:7062/swagger/index.html) in the same private browser session. Log in through the catalog. Check [your session](https://localhost:7062/api/me) for your username, roles and permissions.
2. Open [the antiforgery endpoint](https://localhost:7062/api/antiforgery) in another tab of that session. Copy just the plain text into **X-CSRF-TOKEN** on a Swagger write operation after choosing **Try it out**. The browser sends the session cookie automatically. Keep the token private and clear the clipboard after pasting.
3. As testmoderator, create a movie in Blazor with title Cookie checkpoint 01, year 2020, Drama and 100 minutes. In Swagger v1 PATCH its ID with `[{"op":"replace","path":"/duration","value":102}]`. Expect 204 and read back 102. An invalid request token gives 400. Moderator DELETE gives 403. Only the owner should sign in as Admin to remove this disposable record.
4. Sign out in Movies. GET /api/me now returns 401. Start a fresh private session and fetch a new request token for each account. If a form fails, reload the page before resubmitting.

## Upgrading an existing demo

Stop previous hosts first. Back up the database. If the accounts already exist you can apply only the schema change without opening the private files.

```powershell
$env:ConnectionStrings__MovieApi = 'Server=lpc:localhost;Database=MovieApiAuthDemo;Integrated Security=True;TrustServerCertificate=True'
dotnet ef database update --context AccountDbContext --project src/MovieApi -- --environment Development
Remove-Item Env:ConnectionStrings__MovieApi
```

See [ADR 07](../ADR/ADR-07-Identity-Sessions.md) for rollback. Use a separate database for historical snapshots.

## Rotation and removal

Normal login reads SQL Server, so move the credentials into your password manager and remove local input files when setup is complete. For rotation use Identity's password reset process through a trusted administrator and revoke existing sessions. For disposable demos you can instead recreate the isolated demo database from scratch after confirming no data needs preserving and seed with fresh inputs. Editing a file alone cannot reset a password. Never reuse the demo credentials elsewhere.

## How one login covers two interfaces

In [AccountRoles](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/4d9e282/src/MovieApi/Security/AccountRoles.cs), the provisioning process assigns permissions to roles. Identity builds the signed-in user's claims from the account store. In PR 48, [CatalogAuthorization](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/4d9e282/src/MovieApi.Presentation/Security/CatalogAuthorization.cs) names the policies used by both interfaces.

```mermaid
flowchart TD
    AccountRoles -->|role grants| DB[(AccountDbContext)]
    DB -->|users and claims| Identity[ASP.NET Core Identity]
    Identity -->|sign in| Cookie[Browser session cookie]
    Cookie --> Forms[Blazor form POST]
    Cookie --> API[Swagger API write]
    Forms -->|page policy| Auth[Server authorization]
    API -->|action policy| Auth
    Auth -->|allowed| CSRF{Valid request token?}
    CSRF -->|Yes| Services[Catalog services]
    CSRF -->|No| Reject[Reject write]
```

For a movie edit, Blazor supplies the request token through a hidden form field. Swagger uses a header. The sequence below follows a successful Swagger edit. For a bearer-only comparison see [the Practice diagrams](local-jwt.md).

Compare the [JWT exercise at 58d74d9](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/58d74d989fdd3cbb8e69ade85094c4169fe1a68b/docs/guides/local-jwt.md) with the [Identity checkpoint at 872e634](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/872e634cddc3a350095cd6f2ebb11b552bf2bbbe/docs/guides/demo-accounts.md). In this version Blazor forms and Swagger use the same origin. The browser sends the HttpOnly cookie automatically. A request token helps the server reject unwanted submissions from other sites.

```mermaid
sequenceDiagram
    participant Browser
    participant Host as MovieApi
    participant Action as MoviesController
    Browser->>Host: Submit Blazor login form
    Host-->>Browser: Set Identity cookie
    Browser->>Host: GET /api/antiforgery with cookie
    Host-->>Browser: Request token
    Browser->>Host: PATCH movie with cookie and X-CSRF-TOKEN
    Host->>Host: Authenticate and require catalog.write
    Host->>Host: Validate antiforgery token
    Host->>Action: Dispatch authorized request
    Action-->>Browser: 204 after successful update
```

[IdentityExtensions](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/4d9e282/src/MovieApi/Extensions/IdentityExtensions.cs) configures the session. [Program](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/4d9e282/src/MovieApi/Program.cs) orders the checks. An absent session gives 401 on a protected API route. A missing permission gives 403. An authorized write with an invalid request token gives 400. Blazor forms use a hidden field for the request token and enforce the same permission policies on the server.

For React, decide where the frontend will run before choosing cross-origin settings. A same-origin client can read `/api/me` and follow the same request token flow. Hiding a button never grants or enforces access.
