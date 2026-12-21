# Local development and verification

Use the standard profile for browsing and [optional pagination data](pagination-practice.md). For the [read-only teacher check](teacher-demo.md) or authenticated writes, go directly to [Identity demo setup](demo-accounts.md). The profiles use separate databases.

## SQL Server

The Windows Development configuration uses Windows Authentication, the local default SQL Server instance, and the `MovieApiDev` database. The development connection trusts the local server certificate. From the repository root, create the local databases and apply the EF Core migrations.

```powershell
sqlcmd -S lpc:localhost -E -C -b -i scripts/sql/create-movieapi-databases.sql
dotnet tool restore
dotnet ef database update --context MovieDbContext --project src/MovieApi.Data --startup-project src/MovieApi -- --environment Development
dotnet ef database update --context AccountDbContext --project src/MovieApi -- --environment Development
```

Set `ConnectionStrings__MovieApi` to use another database or server. Keep credentials in environment variables or another secret store.

The tracked `scripts/sql/movieapi-schema.sql` contains catalog migrations through `EnforceUniqueMovieTitles`. Generate separate catalog and account scripts in PowerShell for review. Compare the catalog SQL with the tracked file after migration changes. These commands do not update a database.

```powershell
dotnet ef migrations script --idempotent --context MovieDbContext --project src/MovieApi.Data --startup-project src/MovieApi --output "$env:TEMP/movie-catalog.sql" -- --environment Development
dotnet ef migrations script --idempotent --context AccountDbContext --project src/MovieApi --output "$env:TEMP/movie-accounts.sql" -- --environment Development
```

## Run the application

```powershell
dotnet run --project src/MovieApi --launch-profile https
```

The `http` and `https` profiles apply pending catalog migrations and populate an empty catalog with demo data. Startup preserves existing catalog entries. Set `SeedData__Enabled` to `false` on your local profile to skip startup initialization.

With the HTTPS profile running, open `src/MovieApi/MovieApi.http` in an HTTP client. The first request returns a documentary page and an `X-Pagination` header. Set `@movieId` to an existing ID before requesting reviews. The anonymous movie POST should return 401.

The public Blazor catalog is at `/movies`. The [Blazor walkthrough](blazor-walkthrough.md) covers the pages and forms. For authenticated writes use [the isolated Identity demo](demo-accounts.md). The regular HTTPS profile uses MovieApiDev and has no seeded teacher accounts.

## Run verification

```powershell
dotnet test MovieApi.slnx -c Release
# Or restore, build, and test with the verification script.
pwsh -File scripts/verify.ps1
```

On Windows, the integration tests default to the local SQL Server instance. They create and remove databases named `MovieApiIntegrationTests_<id>`. Set `MOVIEAPI_TEST_SQLSERVER` to a connection string with database creation and removal permissions when targeting another development or test instance. GitHub Actions uses a disposable SQL Server container.

GitHub shows separate **Build** and **xUnit tests** checks. Pull requests build automatically. Add the `run-tests` label to run the full xUnit suite on that PR and its later commits while the label is attached. For a manual run, open **Actions → Verify → Run workflow** and select the branch. CI treats build warnings as errors.

The Verify workflow checks `main` nightly at 03:17 Stockholm time. It runs the suite if the current commit lacks a successful nightly or manual test run on `main`. A failure is retried the next night if the same commit is still current.
