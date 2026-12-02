# Configure Entra sign-in

MovieAPI uses an Entra workforce tenant for OpenID Connect sign-in. ASP.NET Core stores the resulting session in an HTTP-only cookie sent over HTTPS. Public catalog pages work before you set up the tenant.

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

[Microsoft Learn Entra guide](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/blazor-web-app-with-entra?view=aspnetcore-10.0)
