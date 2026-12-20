# Movie API

Search movies, manage a cast and review films through an ASP.NET Core REST API and a Blazor catalog. The .NET 10 host uses EF Core with SQL Server and shares an Identity session between Blazor and Swagger.

**Who gets the last cast slot?** A documentary has nine actors and two editors each add one. The [repository](src/MovieApi.Data/CastAssignmentRepository.cs) locks that movie while it counts and saves. The [concurrency test](tests/MovieApi.IntegrationTests/CastApiTests.cs) pauses the first save and checks that one request succeeds and the other gets 409.

[Trace the request](docs/architecture/cast-assignment-sequence.md) · [Architecture](docs/architecture/overview.md) · [Teacher demo](docs/guides/teacher-demo.md) · [Tests](tests/README.md) · [DocFX and C# reference](https://rakivojoy.github.io/ReEducation-MovieApi/)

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

[Decision records and contributor guides](docs/README.md)
