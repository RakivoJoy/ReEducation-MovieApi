# MovieApi class diagram

```mermaid
classDiagram
    direction TB
    MoviesController ..> IServiceManager
    ActorsController ..> IServiceManager
    ReviewsController ..> IServiceManager
    CastActorsController ..> IActorService

    ServiceManager ..|> IServiceManager
    IServiceManager --> IMovieService
    IServiceManager --> IActorService
    IServiceManager --> IReviewService

    MovieCatalog ..|> IMovieService
    ActorService ..|> IActorService
    ReviewService ..|> IReviewService
    MovieCatalog ..> IUnitOfWork
    ActorService ..> IUnitOfWork
    ReviewService ..> IUnitOfWork

    UnitOfWork ..|> IUnitOfWork
    IUnitOfWork --> IMovieRepository
    IUnitOfWork --> IActorRepository
    IUnitOfWork --> IReviewRepository
    IUnitOfWork --> ICastAssignmentRepository

    MovieRepository ..|> IMovieRepository
    ActorRepository ..|> IActorRepository
    ReviewRepository ..|> IReviewRepository
    CastAssignmentRepository ..|> ICastAssignmentRepository
    UnitOfWork ..> MovieDbContext
    MovieRepository ..> MovieDbContext
    ActorRepository ..> MovieDbContext
    ReviewRepository ..> MovieDbContext
    CastAssignmentRepository ..> MovieDbContext
```

Controllers call service contracts. Services use the unit-of-work contract to access repositories and save staged changes. The unit of work and repository implementations share one scoped EF Core context. The cast assignment repository manages the transaction for assigning a role through the movie API.

`MovieRepository` projects catalog queries into response DTOs. `MovieDetailDto` carries genre names and composes separate DTOs for optional movie details, reviews, and cast. The [entity-relationship diagram](database-erd.md) shows the persisted relationships.

[Controllers](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/main/src/MovieApi.Presentation/Controllers) · [Movie DTO](xref:MovieApi.DTOs.MovieDto) · [EF mappings](xref:MovieApi.Data.MovieDbContext)
