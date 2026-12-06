# Clean Architecture Phase 2 walkthrough

This walkthrough compares the repository and Unit of Work checkpoint with the service-layer changes. Movie reads and movie creation show where the responsibilities sit. [PR #26](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/26), [PR #27](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/27), [Clean Architecture backlog](../TODO-CLEAN-ARCHITECTURE.md)

## Before and after the service layer
/// <inheritdoc />
```mermaid
flowchart LR
    subgraph Before[PR #26 - repository and Unit of Work checkpoint]
        direction TB
        OldApi[MoviesController] -->|List movies| OldWork[IUnitOfWork.Movies]
        OldGrid[CatalogGrid] -->|Read a page| OldRepo[IMovieRepository]
        OldWork --> OldRepo
        OldRepo --> OldDb[MovieDbContext]
    end

    subgraph After[PR #27 - service layer]
        direction TB
        Api[MoviesController] -->|List movies| Manager[IServiceManager.Movies]
        Grid[CatalogGrid] -->|Read a page| Service[IMovieService / MovieCatalog]
        Manager --> Service
        Service --> Work[IUnitOfWork.Movies]
        Work --> Repo[IMovieRepository / MovieRepository]
        Repo --> Db[MovieDbContext]
    end
```

`IServiceManager.Movies` exposes the movie service to controllers. Blazor forms and details use `IMovieService` directly. `CatalogGrid` resolves the same service in a fresh DI scope for each load, so its scoped `MovieDbContext` is disposed when the load finishes. QuickGrid supplies the sort, and `MovieRepository.ReadPageAsync` counts matches and applies sorting and paging in SQL Server. [MoviesController](../../src/MovieApi.Presentation/Controllers/MoviesController.cs), [CatalogGrid](../../src/MovieApi/Components/CatalogGrid.razor), [DI registrations](../../src/MovieApi/Program.cs), [MovieRepository](../../src/MovieApi.Data/MovieRepository.cs)

## How a movie creation is saved

```mermaid
sequenceDiagram
    participant API as MoviesController
    participant Service as MovieCatalog
    participant Work as UnitOfWork
    participant Repo as MovieRepository
    participant EF as MovieDbContext
    participant SQL as SQL Server

    API->>Service: CreateAsync via IServiceManager.Movies
    Service->>Work: Get Movies repository
    Work-->>Service: IMovieRepository
    Service->>Repo: Add(movie)
    Repo->>EF: Movies.Add(movie)
    Note over Repo,EF: EF Core tracks the new movie
    Service->>Work: CompleteAsync()
    Work->>EF: SaveChangesAsync()
    EF->>SQL: INSERT movie
    SQL-->>EF: Generated movie ID
    EF-->>Work: SaveChangesAsync completes
    Work-->>Service: Save completed
    Service-->>API: MovieDto
    Note right of API: HTTP 201 Created
```

The repository and Unit of Work receive the same scoped `MovieDbContext`. `Add` stages the entity, and `CompleteAsync` saves changes tracked by that context. The same mechanism lets a service stage changes through multiple repositories before saving them together. [MovieCatalog](../../src/MovieApi.Services/MovieCatalog.cs), [UnitOfWork](../../src/MovieApi.Data/UnitOfWork.cs)

## Planned genre model

The current model stores one `Movie.Genre` string. CA-29–CA-32 plan to backfill that value into `MovieGenre` assignments and let movies share reusable `Genre` rows.

```mermaid
erDiagram
    Movie ||--|{ MovieGenre : has
    Genre ||--o{ MovieGenre : appears_in
```

Each assignment belongs to one movie and one genre. The application requires at least one genre per movie, and the planned unique `(MovieId, GenreId)` key prevents duplicate assignments. The existing single-name API filter will match movies that have that genre among their assignments. [Genre design and tickets](../TODO-CLEAN-ARCHITECTURE.md#design-decisions-for-review)
