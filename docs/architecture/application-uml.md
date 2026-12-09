# MovieApi class diagram

```mermaid
classDiagram
    direction TB

    namespace Presentation {
        class MoviesController
        class ActorsController
        class ReviewsController
        class CastActorsController
    }

    namespace Application {
        class IServiceManager
        class IMovieService
        class IActorService
        class IReviewService
        class ServiceManager
        class MovieCatalog
        class ActorService
        class ReviewService
        class IUnitOfWork
        class IMovieRepository
        class IActorRepository
        class IReviewRepository
        class ICastAssignmentRepository
    }

    namespace Domain {
        class Movie
        class MovieDetails
        class Genre
        class Review
        class Actor
        class MovieActor
    }

    namespace Infrastructure {
        class UnitOfWork
        class MovieRepository
        class ActorRepository
        class ReviewRepository
        class CastAssignmentRepository
        class MovieDbContext
    }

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

    MovieCatalog ..> Movie
    IMovieRepository ..> Movie
    IMovieRepository ..> Genre
    IActorRepository ..> Actor

    Movie "1" -- "0..1" MovieDetails
    Movie "1" -- "0..*" Review
    Movie "0..*" -- "0..*" Genre
    Movie "1" -- "0..*" MovieActor
    Actor "1" -- "0..*" MovieActor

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

Presentation maps to `MovieApi.Presentation`. The Application layer includes service contracts from `MovieApi.Service.Contracts`, their implementations from `MovieApi.Services`, and the persistence interfaces currently declared in `MovieApi.Core`. Domain shows the catalog entities from `MovieApi.Core/Models`. Infrastructure maps to `MovieApi.Data`, which implements the persistence interfaces.

`MovieActor` represents a cast membership and carries an actor's role for a particular movie. The [entity-relationship diagram](database-erd.md) shows how the database stores these associations, including the `MovieGenre` join table. Some business rules currently run in Application. For example, `MovieCatalog` applies documentary cast and budget limits, and `ReviewService` chooses the review limit based on the movie's age.

Controllers call service contracts. Services use the unit-of-work contract to access repositories and save staged changes. The unit of work and repository implementations share one scoped EF Core context. The cast assignment repository manages the transaction for assigning a role through the movie API.

`MovieRepository` projects catalog queries into response DTOs. `MovieDetailDto` carries genre names and composes separate DTOs for optional movie details, reviews, and cast.

[Controllers](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/main/src/MovieApi.Presentation/Controllers) · [Movie DTO](xref:MovieApi.DTOs.MovieDto) · [EF mappings](xref:MovieApi.Data.MovieDbContext)
