# MovieApi class diagram

```mermaid
classDiagram
    MoviesController ..> MovieQueries
    MoviesController ..> MovieCatalog
    MoviesController ..> CastAssignmentRepository
    MoviesController ..> MovieActorCreateDto
    MoviesController ..> MovieDto
    MoviesController ..> MovieDetailDto
    ActorsController ..> MovieDbContext
    ActorsController ..> ActorDto
    ReviewsController ..> MovieDbContext
    ReviewsController ..> ReviewDto
    CastAssignmentRepository ..> MovieDbContext
    MovieQueries ..> MovieDbContext
    MovieCatalog ..> MovieDbContext
    MovieDetailDto --> MovieDetailsDto
    MovieDetailDto --> MovieCastMemberDto
    MovieDetailDto --> ReviewDto
    MovieDbContext ..> Movie
    MovieDbContext ..> Actor
    MovieDbContext ..> MovieDetails
    MovieDbContext ..> Review
    MovieDbContext ..> MovieActor
    Movie "1" --> "0..1" MovieDetails
    Movie "1" --> "0..*" Review
    Movie "1" --> "0..*" MovieActor
    MovieActor "0..*" --> "1" Actor
```

Catalog queries project EF Core entities into response DTOs. The detail response composes separate DTOs for supplementary information, reviews, and cast. `MovieActor` represents the stored relationship, and `MovieCastMemberDto` exposes the actor profile and role for a particular movie.

[Controllers](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/main/src/MovieApi.Presentation/Controllers) · [Movie DTO](xref:MovieApi.DTOs.MovieDto) · [EF mappings](xref:MovieApi.Data.MovieDbContext)
