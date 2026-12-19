# Practice JWT authorization

Use an isolated Development catalog. From the repository root in PowerShell, generate short-lived tokens using the SDK. It stores a signing key in user secrets. Keep the token values private.

```powershell
$file = New-TemporaryFile
[IO.File]::WriteAllText($file.FullName, '{}')
$common = @('--project','src/MovieApi','--scheme','Practice','--appsettings-file',$file.FullName,'--audience','movie-api','--valid-for','15m','-o','token')
$user = dotnet user-jwts create @common --role User --scope reviews.create
$editor = @('--scope','reviews.create','--scope','reviews.delete','--scope','catalog.write')
$moderator = dotnet user-jwts create @common --role Moderator @editor
$admin = dotnet user-jwts create @common --role Admin @editor --scope movies.delete
$env:AuthMode = 'Practice'
dotnet run --project src/MovieApi --launch-profile https
```

The [SDK tool](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn) accepts multiple scopes. Practice mode translates each scope into a permission. The role alone grants no API writes.

Use a separate terminal for requests or copy one token to Swagger UI before starting the server. Test a valid PATCH on a disposable movie with each token. Expect 403 for User and success for Moderator and Admin. Clear authorization to check 401. Only Admin can delete the movie. Close the shell to clear the environment override.

For example, send `DELETE /api/movies/1` against a disposable record. A Moderator token allows edits but returns 403 for deletion. Confirm `GET /api/movies/1` still succeeds. Send the delete again with Admin and verify a subsequent GET returns 404. These checks apply in Practice and Identity modes. The legacy Entra configuration keeps the previous classroom write behavior.
