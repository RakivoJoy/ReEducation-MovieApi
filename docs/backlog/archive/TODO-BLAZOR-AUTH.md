# Verify Blazor authentication before the pull request

The automated tests cover the sign-in challenge, authorization policies, antiforgery, and signed test tokens. The remaining check is a round trip through a real Microsoft Entra tenant. Use a development tenant where you can register applications, grant consent, and assign roles, or ask its administrator to do those steps. Use one editor account and one viewer account that can sign in.

## Set up the browser app

- [ ] Register a single-tenant **Web** app named **MovieAPI Web Dev**. Add both Web redirect URIs.
  - `https://localhost:7062/signin-oidc`
  - `https://localhost:7062/signout-callback-oidc`
- [ ] In **App roles**, create an enabled role with value `Catalog.Editor` and member type **Users/Groups**. Under **Enterprise applications → MovieAPI Web Dev → Users and groups**, assign that role to the editor only. The viewer needs sign-in access without the editor role. If your tenant requires assignments, use a separate viewer role for that account.
- [ ] Create a short-lived development client secret and save its **value** in .NET User Secrets. Use the tenant ID and web app client ID under `EntraWeb`. The [Entra setup guide](../../guides/blazor-entra.md) has the exact configuration commands. Keep the secret and tokens out of commits, screenshots, and the PR.
- [ ] Stop any existing MovieAPI session using port `5087`. The current VS Code **Debug MovieApi (HTTP)** configuration runs the public catalog at `http://localhost:5087/movies`.
- [ ] Run `dotnet dev-certs https --trust` to create or trust the local HTTPS development certificate. Then run `dotnet run --project src/MovieApi --launch-profile https` and open [the HTTPS catalog](https://localhost:7062/movies) for Entra testing.

[Microsoft Learn Entra sign-in guide](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/blazor-web-app-with-entra?view=aspnetcore-10.0) · [Microsoft Learn app role assignments](https://learn.microsoft.com/en-us/entra/identity-platform/howto-add-app-roles-in-apps)

## Check browser access

- [ ] In a private window, browse and search anonymously. Open `/movies/create` directly and confirm it sends you through sign-in.
- [ ] Sign in as the viewer. Confirm the catalog loads, editor links are hidden, and opening `/movies/create` directly returns **403**.
- [ ] Sign in as the editor in a separate browser session. Create a throwaway movie, edit it, and delete it through the confirmation page. Confirm each change in the catalog.
- [ ] Use **Sign out**. After returning from Entra, confirm **Sign in** is visible again and an editor URL requires sign-in.

## Set up an API test client

- [ ] Register a separate single-tenant app named **MovieAPI API Dev**. Set `api.requestedAccessTokenVersion` to `2` in its Microsoft Graph app manifest. Under **Expose an API**, set the Application ID URI to `api://<api-client-id>` and create the enabled delegated scope `Catalog.Write`.
- [ ] Create the `Catalog.Editor` user role on **MovieAPI API Dev** as well. Assign it to the editor under that app's **Enterprise applications** entry. The web app and API have separate role assignments.
- [ ] Set `EntraApi:TenantId` and `EntraApi:ClientId` in User Secrets using the [API setup commands](../../guides/blazor-entra.md#configure-api-access). Restart MovieAPI.
- [ ] Use a development OAuth client that can request `api://<api-client-id>/Catalog.Write` on behalf of a user. Grant the client **delegated** permission to this scope and arrange consent under your tenant's policy. If you already have a suitable client, use it. The following settings are one way to test with Postman Desktop.

| Postman option | Value |
| --- | --- |
| App registration | A separate single-tenant public test client with a **Mobile and desktop applications** redirect URI matching Postman's callback |
| Authorization | OAuth 2.0, **Authorization Code (With PKCE)**, **Authorize using browser** |
| Callback URL | The exact callback Postman displays, commonly `https://oauth.pstmn.io/v1/browser-callback` |
| Auth URL | `https://login.microsoftonline.com/<tenant-id>/oauth2/v2.0/authorize` |
| Access Token URL | `https://login.microsoftonline.com/<tenant-id>/oauth2/v2.0/token` |
| Client ID | The public test client's application ID |
| Code Challenge Method | SHA-256 |
| Scope | `api://<api-client-id>/Catalog.Write` |
| Client Secret | Leave empty for the public test client |

[Microsoft Learn API scopes and permissions](https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-configure-app-expose-web-apis) · [Postman OAuth configuration](https://learning.postman.com/docs/use/send-requests/authorization/oauth-20/)

## Check API access

Send requests to `https://localhost:7062`. Use a fresh **access token** for each account so a cached editor token cannot affect the viewer test.

| Check | Expected result |
| --- | --- |
| `GET /api/movies` with no token | **200** |
| `POST /api/movies` with no token | **401** |
| `POST /api/movies` with a viewer token and the write scope | **403** |
| `POST /api/movies` with an editor token and the write scope | **201** with a movie ID and a `Location` header |
| `DELETE /api/movies/{id}` for the newly created test record, using the editor token | **204** |

Use this JSON body for the POST checks. Set the request content type to `application/json`.

```json
{
  "title": "Auth verification test",
  "year": 2024,
  "genre": "Drama",
  "duration": 100
}
```

- [ ] Record the commit SHA and observed results in the PR. These checks cover the remaining live verification for BLAZOR-04, BLAZOR-05, and BLAZOR-22. Record any tenant or consent issue that prevented a check.
