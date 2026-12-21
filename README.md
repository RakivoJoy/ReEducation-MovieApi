# Movie API

Browse movies, cast lists and reviews in Blazor, or query the same catalog through a versioned ASP.NET Core REST API. Both interfaces share application services and one Identity session.

**C# · .NET 10 · Blazor · EF Core · SQL Server · xUnit**

## Learning with AI - EALC

I invented the [Educational AI Development Lifecycle (EALC)](docs/guides/ealc.md) to turn each change into a learning exercise. I predict the outcome, check the agent’s work and explain the result before review the changes via PR.

[Eight-step cycle](docs/guides/ealc.md#follow-one-change-through-the-cycle) · [Personal and agent commits](docs/guides/ealc.md#keep-personal-and-agent-commits-separate) · [Pull request review](docs/guides/ealc.md#take-the-change-through-pull-request-review)

## Run locally

<details>
<summary>Windows setup with .NET 10 and SQL Server</summary>

Install the .NET 10 SDK, SQL Server, and `sqlcmd`. On Windows, run these commands from the repository root to use the default local SQL Server instance with Windows Authentication.

```powershell
sqlcmd -S lpc:localhost -E -C -b -i scripts/sql/create-movieapi-databases.sql
dotnet tool restore
dotnet ef database update --context MovieDbContext --project src/MovieApi.Data --startup-project src/MovieApi -- --environment Development
dotnet ef database update --context AccountDbContext --project src/MovieApi -- --environment Development
dotnet run --project src/MovieApi --launch-profile https
```

</details>

Open `/movies` for the catalog or `/swagger` for the API. The [local development guide](docs/guides/local-development.md) separates everyday browsing from the isolated [Identity demo](docs/guides/demo-accounts.md) for signed-in writes.

Run `dotnet test MovieApi.slnx -c Release` to verify the solution. The [contributor index](docs/README.md) collects seven design decisions, including pagination, versioning and shared sessions.

## Clean Architecture in the movie catalog

```mermaid
flowchart TB
    UI["Presentation<br/>API controllers and Blazor"]
    DB["Infrastructure<br/>EF Core repositories"]
    subgraph App["Application"]
        API["Service contracts"]
        Rules["MovieCatalog and business rules"]
        Rules -. implements .-> API
    end
    Core["Core<br/>Domain entities, DTOs and repository interfaces"]
    UI --> API
    API --> Core
    Rules --> Core
    DB -. implements .-> Core
```

Arrows point toward the types each layer depends on. Both the application and infrastructure depend on Core. That lets `MovieCatalog` define the cast limit without depending on EF Core or SQL Server.

The [ASP.NET Core host](src/MovieApi/Program.cs) wires the layers together. See the [architecture overview](docs/architecture/overview.md) for the exact project references.

- [Who gets the last cast slot?](docs/architecture/cast-assignment-sequence.md)
- [How does a Blazor login reach Swagger?](docs/architecture/identity.md#how-does-a-blazor-login-reach-swagger)
- [Where is an actor’s role stored?](docs/architecture/database-erd.md)

## More examples

| Explore | What to look for |
| --- | --- |
| [Teacher demo](docs/guides/teacher-demo.md) | Open the same create form as a User and a Moderator. Only the Moderator reaches the form. No save required. |
| [Atomic JSON Patch](docs/ADR/ADR-02-Atomic-Movie-Patch.md) | Change duration and synopsis together. If either change fails validation, neither is saved. |
| [Testing strategy](tests/README.md) | Unit tests isolate business rules. Integration tests exercise HTTP, authorization and persistence in disposable SQL Server databases. |


[**304 tests passed**](docs/backlog/archive/TODO-HOUSEKEEPING.md#hk-06-document-and-verify-each-housekeeping-delivery) in the housekeeping run, with 31 unit tests and 273 integration tests. [Browse the documentation and C# reference](https://rakivojoy.github.io/ReEducation-MovieApi/).
