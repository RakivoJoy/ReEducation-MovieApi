# Clean Architecture Phase 2 walkthrough

This walkthrough compares the repository and Unit of Work checkpoint with the service-layer changes. Movie reads and movie creation show where the responsibilities sit. [PR #26](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/26), [PR #27](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/27), [Clean Architecture backlog](../backlog/archive/TODO-CLEAN-ARCHITECTURE.md)

The first two diagrams show the Phase 2 checkpoints. See the [application UML](../architecture/application-uml.md) for the current service and repository dependencies.

## Before and after the service layer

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

## Genre model after Phase 3

At the Phase 2 checkpoint, each movie stored a single `Movie.Genre` string. Phase 3 migrated those values into reusable `Genres` rows and assigned them to movies through `MovieGenres`.

```mermaid
erDiagram
    Movies ||--o{ MovieGenres : has
    Genres ||--o{ MovieGenres : classifies
```

Each assignment belongs to one movie and one genre. SQL Server permits zero or more assignments per movie and prevents duplicates with the composite primary key `(MovieId, GenreId)`. The movie service requires at least one existing genre on create and edit. The single-name API filter matches movies with that genre among their assignments. [SQL Server ER diagram](../architecture/database-erd.md) · [Genre design and tickets](../backlog/archive/TODO-CLEAN-ARCHITECTURE.md#design-decisions-for-review)
