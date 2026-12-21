# Movie API

Browse movies, cast lists and reviews in Blazor, or query the same catalog through a versioned ASP.NET Core REST API. Both interfaces share application services and one Identity session.

**C# · .NET 10 · Blazor · EF Core · SQL Server · xUnit**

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

## Who gets the last cast slot?

A documentary has nine actors and a limit of ten. Two editors add different actors at the same time. If both requests count nine before either saves, both could claim the last slot.

`POST /api/movies/{movieId}/actors/{actorId}`

```mermaid
flowchart LR
    A[Controller] --> B[Service] --> C[Repository] --> D[(SQL Server)]
```

[MovieCatalog](src/MovieApi.Services/MovieCatalog.cs) defines the genre rule. The [cast repository](src/MovieApi.Data/CastAssignmentRepository.cs) locks that movie before counting and holds the lock through commit.

| Request | What happens | Response |
| --- | --- | --- |
| First editor | Counts nine and saves the tenth actor | **201 Created** |
| Second editor | Waits for the lock, counts ten and leaves the cast unchanged | **409 Conflict** |

The [concurrency test](tests/MovieApi.IntegrationTests/CastApiTests.cs) pauses the first save to force the overlap. [See the sequence diagram](docs/architecture/cast-assignment-sequence.md) for the order of calls.

## How does a Blazor login reach Swagger?

```mermaid
sequenceDiagram
    participant Browser
    participant Host as MovieApi
    Browser->>Host: Submit login form
    Host-->>Browser: Set Identity cookie
    Browser->>Host: GET /api/antiforgery
    Host-->>Browser: Request token and cookie
    Browser->>Host: Cast POST with X-CSRF-TOKEN
```

The browser sends the Identity cookie to both interfaces. For a cast write, Swagger also needs the request token. The [permission checks](docs/architecture/identity.md) explain why a User gets **403** while a Moderator missing the token gets **400**.

## Where is an actor’s role stored?

```mermaid
erDiagram
    direction LR
    Movies ||--o{ MovieActor : includes
    Actors ||--o{ MovieActor : joins
```

The role belongs to the movie–actor pair. Its composite key prevents duplicate links, so filling an empty role takes no extra cast slot. The [full catalog diagram](docs/architecture/database-erd.md) also covers genres, reviews and movie details.

## More examples

| Explore | What to look for |
| --- | --- |
| [Educational AI Development Lifecycle (EALC)](docs/guides/ealc.md) | Follow a learning goal through testing, separate developer and agent commits, and independent pull request review. |
| [Teacher demo](docs/guides/teacher-demo.md) | Open the same create form as a User and a Moderator. Only the Moderator reaches the form. No save required. |
| [Atomic JSON Patch](docs/ADR/ADR-02-Atomic-Movie-Patch.md) | Change duration and synopsis together. If either change fails validation, neither is saved. |
| [Testing strategy](tests/README.md) | Unit tests isolate business rules. Integration tests exercise HTTP, authorization and persistence in disposable SQL Server databases. |


[**304 tests passed**](docs/backlog/archive/TODO-HOUSEKEEPING.md#hk-06-document-and-verify-each-housekeeping-delivery) in the housekeeping run, with 31 unit tests and 273 integration tests. [Browse the documentation and C# reference](https://rakivojoy.github.io/ReEducation-MovieApi/).
