# Configure Entra sign-in

MovieAPI uses an Entra workforce tenant for OpenID Connect sign-in. ASP.NET Core stores the resulting session in an HTTP-only cookie sent over HTTPS. Public catalog pages work before you set up the tenant.

## Local editor for development

In VS Code, select the first **Run and Debug** profile, **Debug MovieApi (HTTPS, local editor)**, and press **F5**. If the app is already running, stop the old debug session before starting this profile.

To enable the same editor from a PowerShell terminal, run these commands from the repository root.

```powershell
$env:DevelopmentAuth__Enabled = 'true'
dotnet run --project src/MovieApi --launch-profile https
```

Open `https://localhost:7062/movies` and choose **Sign in as local editor**. The account can use the Blazor movie create, edit, and delete forms and manage the cast. **Sign out** ends the local browser session.

The application defaults keep the toggle off, including in `appsettings.Development.json`. The dedicated profile enables it for that local `Development` session. To return to Entra sign-in, choose a standard debug profile or set `$env:DevelopmentAuth__Enabled = 'false'` in PowerShell, then restart the app. A local editor cookie is rejected when the toggle is off. The local account receives a browser cookie. Bearer authorization continues to use the Entra API configuration.

## Entra browser sign-in

1. In the Entra admin center, register a single-tenant **Web** application. Add `https://localhost:7062/signin-oidc` and `https://localhost:7062/signout-callback-oidc` as Web redirect URIs.
2. Record the tenant ID and web application client ID. Create a test credential for this registration. Under **App roles**, create a user role with value `Catalog.Editor`. Assign it to each editor under the application's **Enterprise applications** entry.
3. Store the development settings in ASP.NET Core User Secrets from the repository root.

```powershell
dotnet user-secrets set 'EntraWeb:Instance' 'https://login.microsoftonline.com/' --project src/MovieApi
dotnet user-secrets set 'EntraWeb:TenantId' '<tenant-id>' --project src/MovieApi
dotnet user-secrets set 'EntraWeb:ClientId' '<web-client-id>' --project src/MovieApi
dotnet user-secrets set 'EntraWeb:ClientSecret' '<development-credential>' --project src/MovieApi
```

Run `dotnet run --project src/MovieApi --launch-profile https` and open `https://localhost:7062/movies`. Choose **Sign in** and verify that the browser returns to the catalog with your account name. Then choose **Sign out** and verify that Entra returns you to the public catalog with the **Sign in** link visible again. Keep the production credential in the deployment secret store.

## Optional bearer authorization for a separate branch

Catalog API reads and writes are open for the classroom walkthrough. Swagger can call them without an access token. Blazor editor pages still require editor sign-in. To restore bearer protection on another branch, reapply the `ApiCatalogEditor` policy to the catalog write actions and configure the API registration below.

1. Register a separate single-tenant **API** application in the same tenant. In the Microsoft Graph app manifest, set `api.requestedAccessTokenVersion` to `2`.
2. Under **Expose an API**, set its Application ID URI to `api://<api-client-id>` and create the delegated scope `Catalog.Write`. Define the user app role `Catalog.Editor` on this registration and assign it to the editors.
3. Give your API client application's registration delegated permission to the scope. It must request `api://<api-client-id>/Catalog.Write` on behalf of the signed-in user and supply the resulting access token in the `Authorization: Bearer <access-token>` header.

```powershell
dotnet user-secrets set 'EntraApi:TenantId' '<tenant-id>' --project src/MovieApi
dotnet user-secrets set 'EntraApi:ClientId' '<api-client-id>' --project src/MovieApi
```

Public API reads still work without a token. The API responds with HTTP 401 for a missing or invalid access token and HTTP 403 for a valid token without both the delegated scope and editor role.

[Microsoft Learn Entra guide](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/blazor-web-app-with-entra?view=aspnetcore-10.0) · [Verify scopes and roles in a protected API](https://learn.microsoft.com/en-us/entra/identity-platform/scenario-protected-web-api-verification-scope-app-roles)
