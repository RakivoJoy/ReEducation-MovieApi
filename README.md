# Movie API

A .NET 10 REST API and Blazor catalog for movies, genres, cast, and reviews, backed by SQL Server. Application code lives in `src/` and xUnit tests live in `tests/`.

## Run locally

Install the .NET 10 SDK, SQL Server, and `sqlcmd`. On Windows, run these commands from the repository root to use the default local SQL Server instance with Windows Authentication.

```powershell
sqlcmd -S lpc:localhost -E -C -b -i scripts/sql/create-movieapi-databases.sql
dotnet tool restore
dotnet ef database update --context MovieDbContext --project src/MovieApi.Data --startup-project src/MovieApi -- --environment Development
dotnet ef database update --context AccountDbContext --project src/MovieApi -- --environment Development
dotnet run --project src/MovieApi --launch-profile https
```

Open `/movies` for the Blazor catalog or `/swagger` for the API. Run `dotnet test MovieApi.slnx -c Release` to verify the solution. See the [local development guide](docs/guides/local-development.md) for database configuration, editor sign-in, and verification.

## Documentation

- [Architecture overview and diagrams](docs/architecture/overview.md)
- [Decision records and contributor docs](docs/README.md)
- [Active development backlogs](docs/backlog/)
- [Teacher quick check](docs/guides/teacher-demo.md)
- [Identity accounts and Swagger writes](docs/guides/demo-accounts.md)
- [Historical JWT walkthrough](docs/guides/local-jwt.md)
- [Practice pagination](docs/guides/pagination-practice.md)
- [Manual regression checklist](docs/guides/manual-regression-tests.md)
- [DocFX site and C# API reference](https://rakivojoy.github.io/ReEducation-MovieApi/)
