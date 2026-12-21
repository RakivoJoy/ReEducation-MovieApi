# Movie API

<!-- Keep this page aligned with the root README. Use site-relative article links and GitHub links for repository files. -->

Browse movies, cast lists and reviews in Blazor, or query the same catalog through a versioned ASP.NET Core REST API. Both interfaces share application services and one Identity session.

**C# · .NET 10 · Blazor · EF Core · SQL Server · xUnit**

## Learning with AI - EALC

I invented the [Educational AI Development Lifecycle (EALC)](guides/ealc.md) to turn each change into a learning exercise. I predict the outcome, check the agent’s work and explain the result in a pull request for a peer to review.

```mermaid
block-beta
    columns 3
    goal("1 · Set a goal<br/>and predict") space plan("2 · Plan together<br/>and agree on scope")
    space titleBox["Education AI<br/>Lifecycle"] space
    learn("4 · Review<br/>and reflect") space build("3 · Implement<br/>and test")
    goal --> plan
    plan --> build
    build --> learn
    learn --> goal
    classDef human fill:#d1fae5,stroke:#047857,color:#064e3b
    class goal,learn human
    style plan fill:#dbeafe,stroke:#2563eb,color:#172554
    style build fill:#fef3c7,stroke:#b45309,color:#78350f
    style titleBox fill:#172554,stroke:#60a5fa,stroke-width:3px,color:#ffffff,font-weight:bold,font-size:20px
```

[Eight-step cycle](guides/ealc.md#follow-one-change-through-the-cycle) · [Personal and agent commits](guides/ealc.md#keep-personal-and-agent-commits-separate) · [Pull request review](guides/ealc.md#take-the-change-through-pull-request-review)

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

Open `/movies` for the catalog or `/swagger` for the API. The [local development guide](guides/local-development.md) separates everyday browsing from the isolated [Identity demo](guides/demo-accounts.md) for signed-in writes.

Run `dotnet test MovieApi.slnx -c Release` to verify the solution. The [contributor index](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/docs/README.md) collects seven design decisions, including pagination, versioning and shared sessions.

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

The [ASP.NET Core host](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi/Program.cs) wires the layers together. See the [architecture overview](architecture/overview.md) for the exact project references.

- [Who gets the last cast slot?](architecture/cast-assignment-sequence.md)
- [How does a Blazor login reach Swagger?](architecture/identity.md#how-does-a-blazor-login-reach-swagger)
- [Where is an actor’s role stored?](architecture/database-erd.md)

## More examples

| Explore | What to look for |
| --- | --- |
| [Teacher demo](guides/teacher-demo.md) | Open the same create form as a User and a Moderator. Only the Moderator reaches the form. No save required. |
| [Atomic JSON Patch](ADR/ADR-02-Atomic-Movie-Patch.md) | Change duration and synopsis together. If either change fails validation, neither is saved. |
| [Testing strategy](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/tests/README.md) | Unit tests isolate business rules. Integration tests exercise HTTP, authorization and persistence in disposable SQL Server databases. |


[**304 tests passed**](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/docs/backlog/archive/TODO-HOUSEKEEPING.md#hk-06-document-and-verify-each-housekeeping-delivery) in the housekeeping run, with 31 unit tests and 273 integration tests. [Browse the C# reference](xref:MovieApi.Controllers.MoviesController) or [review the integration test rationale](guides/test-rationale.md).
