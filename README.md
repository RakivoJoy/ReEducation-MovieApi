# Movie API

Repository structure for a .NET Movie API.

- `src/` contains application code.
- `tests/` contains unit and integration tests.
- `docs/` holds requirements and architecture decisions.
- `scripts/` contains the verification script used locally and in GitHub Actions.
- `AGENTS.md` contains instructions for Codex.

Run `pwsh -File scripts/verify.ps1` from the repository root to restore dependencies, build in Release configuration, and run the tests. CI treats build warnings as errors.

## Documentation

- [DocFX site and C# API reference](https://rakivojoy.github.io/ReEducation-MovieApi/)
- [Architecture overview](docs/architecture/overview.md)
- [Application UML](docs/architecture/application-uml.md)
- [SQL Server entity-relationship diagram](docs/architecture/database-erd.md)
- [Cast assignment sequence diagram](docs/architecture/cast-assignment-sequence.md)

GitHub renders the Mermaid diagrams directly in the linked Markdown files. The DocFX site updates from `main`.

## Local database

On Windows, the Development configuration connects to the local default SQL Server instance using Windows Authentication and the `MovieApiDev` database. From the repository root, provision the database and apply the EF Core migrations:

```powershell
sqlcmd -S lpc:localhost -E -C -b -i scripts/sql/create-movieapi-databases.sql
dotnet tool restore
dotnet ef database update --project src/MovieApi.Data --startup-project src/MovieApi -- --environment Development
```

EF Core migrations define the schema. The [generated SQL script](scripts/sql/movieapi-schema.sql) is available for applying the same migration with `sqlcmd`. Regenerate it after changing migrations with `dotnet ef migrations script --idempotent --project src/MovieApi.Data --startup-project src/MovieApi --output scripts/sql/movieapi-schema.sql -- --environment Development`.

Set `ConnectionStrings__MovieApi` to override the connection for another environment. Keep any credentials in environment variables or another secret store. The checked-in development connection uses the Windows identity and trusts the local server certificate.

Starting the API with the `http` or `https` launch profile applies pending migrations and fills an empty movie catalog with demo films, details, reviews, and actors. An existing movie catalog is left intact on startup. To skip startup initialization for a local profile, set its `SeedData__Enabled` environment variable to `false`.

## Practice API pagination

[The optional SQL script](scripts/sql/seed-pagination-practice.sql) adds 101 movies with the title prefix `Pagination practice`. All 101 are Drama movies from 2090. Of those, 12 also have Documentary and two share a title. Use a disposable database for this exercise so the intentional title tie is separate from the catalog used to practice unique titles.

Apply all migrations to the selected database and run the script explicitly. For example, with an already provisioned disposable database named `MovieApiPagingPractice`:

```powershell
sqlcmd -S lpc:localhost -E -C -b -d MovieApiPagingPractice -i scripts/sql/movieapi-schema.sql
sqlcmd -S lpc:localhost -E -C -b -d MovieApiPagingPractice -i scripts/sql/seed-pagination-practice.sql
```

Point the app at that database using `ConnectionStrings__MovieApi`. Read the JSON metadata in the `X-Pagination` response header.

| Request | Expected result |
| --- | --- |
| `GET /api/movies?genre=Drama&year=2090` | 10 items on page 1, 101 total |
| `GET /api/movies?genre=Documentary&year=2090&page=2` | 2 items, 12 total |
| `GET /api/movies?genre=Drama&year=2090&pageSize=110` | 100 items, effective page size 100 |
| `GET /api/movies?genre=Drama&year=2090&page=2&pageSize=110` | 1 item, effective page size 100 |
| `GET /api/movies?genre=Drama&year=2090&page=3&pageSize=110` | Empty array, 101 total |

## Blazor catalog

The public Blazor catalog is at `/movies`. For optional editor sign-in on your development machine, see [Configure Entra sign-in](docs/guides/blazor-entra.md).

Follow the [Blazor walkthrough](docs/guides/blazor-walkthrough.md) alongside the [22-ticket learning backlog](docs/TODO-BLAZOR.md).

## Database integration tests

Run `dotnet test MovieApi.slnx`. Database tests create and remove temporary databases named `MovieApiIntegrationTests_<id>` on the local default instance on Windows. For another server, set `MOVIEAPI_TEST_SQLSERVER` to a connection string for a login with permission to create and drop those databases. Use a development or test instance. GitHub Actions starts a disposable SQL Server container for these tests.

GitHub shows separate **Build** and **xUnit tests** checks. Pull requests build automatically. Add the `run-tests` label to run the full xUnit suite before merging. New commits also run the suite while the label is attached. Open the **xUnit tests** check to see whether it ran or was skipped. You can also run tests for a branch from **Actions → Verify → Run workflow**.

Verify checks `main` nightly at 03:17 Stockholm time. It runs the full suite only when the current commit has no successful nightly or manual test run on `main`. A failed test run is retried the next night. Unlabeled PRs still run only the Build check.
