# API versioning integration tests

## HTTP contracts and compatibility

`MovieVersionReadTests` seeds three movies in a disposable SQL Server database. The test then requests the same filtered page through all three URLs.

```mermaid
sequenceDiagram
    participant Test as MovieVersionReadTests
    participant App as WebApplicationFactory and ASP.NET Core
    participant SQL as Disposable SQL Server database
    Test->>SQL: Save two movies from 2024 and one from 2023
    loop Legacy URL, v1, and v2
        Test->>App: GET with year=2024, page=2, and pageSize=1
        App->>SQL: Filter, count, and fetch the page
        App-->>Test: HTTP response in the selected version format
    end
    Note over Test: Check the same movie, totalItems=2, and metadata in the expected place
```

## What each test verifies

```mermaid
flowchart LR
    Actor["ActorsApiTests"] --> ActorCheck["Same actor and same 404 through both URLs"]
    Read["MovieVersionReadTests"] --> ReadCheck["Same filtered page with distinct response contracts"]
    Read --> Routing["Invalid paging returns 400 and an unknown version returns 404"]
    Write["MovieVersionWriteTests"] --> Location["201 and a followable Location in the same version"]
    Write --> Rules["V2 validation and cross-version duplicate detection"]
    Swagger["OpenApiTests"] --> Schemas["Swagger offers v1 and v2 with their respective JSON schemas"]
```

A direct controller call can check which route values the action supplies for `Location`. The HTTP test also verifies that ASP.NET Core generates the expected URL and that the client can follow it to the saved movie. The test verifies anonymous creation in the classroom configuration. The two existing bearer authorization tests are marked as skipped.

See [API versioning routes and contracts](api-versioning.md).
