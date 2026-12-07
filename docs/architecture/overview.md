# MovieApi architecture

The `MovieApi` ASP.NET Core host serves the HTTP API and the Blazor catalog. It registers the controllers from `MovieApi.Presentation` as an MVC application part. It also registers scoped application services from `MovieApi.Services` and scoped repositories, a unit of work, and the EF Core context from `MovieApi.Data`.

Controllers use the interfaces in `MovieApi.Service.Contracts` to call application services. Core supplies the entities, request and response DTOs, and persistence interfaces. Data implements those interfaces and owns the <xref:MovieApi.Data.MovieDbContext>, SQL Server mappings, migrations, and demo initialization. The host decides when development seeding runs.

## Assigning a cast role

1. A `POST /api/movies/{movieId}/actors/{actorId}` request reaches `MoviesController`. The action calls `AssignRoleAsync` through `IServiceManager.Movies`.
2. `MovieCatalog` supplies the genre-based cast limit and delegates the write through `IUnitOfWork.CastAssignments`.
3. `CastAssignmentRepository` uses a SQL Server transaction and a per-movie lock to check the cast and save a new `MovieActor` row or fill a missing role on an existing row.
4. The controller maps the outcome to an HTTP response. A new assignment returns 201, filling a missing role returns 204, and a missing resource or conflict returns Problem Details.

## Diagrams

- [Application UML](application-uml.md) shows the main types and their dependencies.
- [SQL Server entity-relationship diagram](database-erd.md) shows the tables, keys, and cardinalities.
- [Cast assignment sequence](cast-assignment-sequence.md) shows the request flow and possible HTTP outcomes.
