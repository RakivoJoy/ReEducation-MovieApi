# MovieApi architecture

ASP.NET Core routes HTTP requests to the movie, actor, and review controllers in the `MovieApi` host. Blazor pages run in the same host. Movie actions delegate catalog reads and writes to `MovieQueries` and `MovieCatalog`, and the cast action delegates role assignment to `ICastAssignmentRepository`.

The host references `MovieApi.Data`, which references `MovieApi.Core`. Core owns the entities and request and response DTOs. Data owns the scoped <xref:MovieApi.Data.MovieDbContext>, SQL Server mappings, migrations, and demo initialization. The host decides when development seeding is enabled. Data applies migrations and seeds an empty catalog.

EF Core translates the application's queries and updates into SQL. For example, SQL Server stores a role on the `MovieActor` join row, and the API exposes it in a movie's cast response.

## Diagrams

- [Application UML](application-uml.md) shows the main types and their dependencies.
- [SQL Server entity-relationship diagram](database-erd.md) shows the tables, keys, and cardinalities.
- [Cast assignment sequence](cast-assignment-sequence.md) shows the request flow and possible HTTP outcomes.
