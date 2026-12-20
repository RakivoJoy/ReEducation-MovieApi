# How does the controller reach SQL Server?

```mermaid
classDiagram
    direction TB
    MoviesController ..> IServiceManager
    IServiceManager --> IMovieService : Movies
    MovieCatalog ..|> IMovieService
    MovieCatalog ..> IUnitOfWork
    IUnitOfWork --> ICastAssignmentRepository : CastAssignments
    CastAssignmentRepository ..|> ICastAssignmentRepository
    CastAssignmentRepository ..> MovieDbContext
```

Hollow triangles point to implemented interfaces. Follow the named properties to see how the controller and service find their collaborators.

[Program.cs](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi/Program.cs) registers scoped services, repositories and the unit of work. For example, resolving `IMovieService` gives the request a [MovieCatalog](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Services/MovieCatalog.cs). Blazor can also use this service directly.

[UnitOfWork](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Data/UnitOfWork.cs) shares a <xref:MovieApi.Data.MovieDbContext> across repositories. Its `CompleteAsync` saves staged changes. The extra interfaces keep SQL out of the service but add a step when tracing calls.

[Cast assignment](cast-assignment-sequence.md) takes a different path. The repository saves inside its own transaction so it can hold a lock across the read and write.
