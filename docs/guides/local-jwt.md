# Practice JWT authorization

This snapshot demonstrates bearer validation without user accounts. Use .NET 10, Windows integrated authentication and local SQL Server with database creation rights. Use an isolated Development catalog. From the repository root in PowerShell, generate short-lived tokens using the SDK. It stores a signing key in user secrets. Keep the token values private.

```powershell
$file = Join-Path $env:TEMP "$([guid]::NewGuid()).json"
[IO.File]::WriteAllText($file, '{}')
$common = @('--project','src/MovieApi','--scheme','Practice','--appsettings-file',$file,'--audience','movie-api','--valid-for','15m','-o','token')
$user = dotnet user-jwts create @common --role User --scope reviews.create
$editor = @('--scope','reviews.create','--scope','reviews.delete','--scope','catalog.write')
$moderator = dotnet user-jwts create @common --role Moderator @editor
$admin = dotnet user-jwts create @common --role Admin @editor --scope movies.delete

```

The [SDK tool](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn) accepts multiple scopes. Practice mode translates each scope into a permission. The role alone grants no API writes.

Keep the first shell open. In a second PowerShell window at the same checkout run the following.

```powershell
$env:ConnectionStrings__MovieApi = 'Server=lpc:localhost;Database=MovieApiJwtReview;Integrated Security=True;TrustServerCertificate=True'
$env:AuthMode = 'Practice'
dotnet run --project src/MovieApi --launch-profile https
```

Open [Swagger](https://localhost:7062/swagger/index.html) and select v1. Use `Set-Clipboard -Value $moderator` in the first shell, paste into **Authorize** and clear the clipboard. Keep credentials out of screenshots. Logout between tokens. Generate new tokens after 15 minutes.

1. Choose POST `/api/Movies`, **Try it out**, and send `{"title":"JWT checkpoint 01","year":2020,"genres":["Drama"],"duration":100}`. Expect 201 and a Location header. Record the new movie ID.
2. On that movie, PATCH with `application/json-patch+json` and `[{"op":"replace","path":"/duration","value":102}]`. Expect 401 without a token, 403 for User, and 204 for Moderator. Read the movie again to verify 102.
3. POST `{"reviewerName":"Demo","comment":"Test","rating":3}` to its reviews endpoint. Compare the actual 401 without credentials with 201 and a Location header for User.
4. DELETE only the recorded movie. Moderator gets 403, Admin gets 204. Verify GET returns 404, log out, clear the clipboard and stop the server with Ctrl+C.

The default Entra profile retains classroom write behavior. Always select Practice for this exercise.
