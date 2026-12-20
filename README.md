# Movie API

Browse movies, cast lists and reviews in Blazor, or query the same catalog through a versioned ASP.NET Core REST API. Both interfaces share application services and one Identity session.

**C# · .NET 10 · Blazor · EF Core · SQL Server · xUnit**

[**303 tests passed**](docs/backlog/archive/TODO-BACKEND-HANDOVER.md#doc-06-verify-the-published-reading-paths-before-handoff) in the handover run, with 31 unit tests and 272 integration tests. [Browse the documentation and C# reference](https://rakivojoy.github.io/ReEducation-MovieApi/).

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

## Inside the backend

| Explore | What to look for |
| --- | --- |
| [Architecture](docs/architecture/overview.md) | Controllers depend on service interfaces. The host wires up implementations, and the data project owns catalog SQL. |
| [Database design](docs/architecture/database-erd.md) | A movie and actor share one cast row. Filling a missing role uses that row even when the cast is full. |
| [Identity and permissions](docs/architecture/identity.md) | A Moderator can edit a movie but gets **403** on deletion. A permitted edit without an antiforgery token gets **400**. |
| [Teacher demo](docs/guides/teacher-demo.md) | Open the same create form as a User and a Moderator. Only the Moderator reaches the form. No save required. |
| [Atomic JSON Patch](docs/ADR/ADR-02-Atomic-Movie-Patch.md) | Change duration and synopsis together. If either change fails validation, neither is saved. |
| [Testing strategy](tests/README.md) | Unit tests isolate business rules. Integration tests exercise HTTP, authorization and persistence in disposable SQL Server databases. |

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
