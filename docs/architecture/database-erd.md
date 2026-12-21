# Catalog database

## Which rows belong to a movie?

```mermaid
erDiagram
    direction LR
    Movies ||--o{ MovieActor : includes
    Actors ||--o{ MovieActor : joins
    Movies ||..o| MovieDetails : has
    Movies ||..o{ Reviews : receives
    Movies ||--o{ MovieGenres : links
    Genres ||--o{ MovieGenres : classifies
```

Read from a movie to its dependents. Each link belongs to exactly one movie. The circles allow zero rows, the fork allows many and the bar limits details to one.

## What prevents duplicates?

| Table | Constraint | Effect |
| --- | --- | --- |
| MovieActor | Primary key (MovieId, ActorId) | One link per pair. [Filling a null role](cast-assignment-sequence.md) takes no extra cast slot. |
| MovieGenres | Primary key (MovieId, GenreId) | A movie can share a genre with other movies but cannot list it twice. |
| MovieDetails | Unique MovieId | At most one details row per movie. |
| Reviews | Non-unique MovieId | Many reviews per movie. Ratings must be 1 through 5. |

The service requires at least one existing genre on create and edit. Deleting a movie removes its details, reviews and both sets of links. Deleting an actor removes its cast links. SQL Server blocks deletion of an assigned genre.

- `IX_Movies_Title` enforces unique titles using the case-insensitive, accent-sensitive collation `Latin1_General_100_CI_AS_SC`. The unique genre name index uses the same collation.
- EF Core uses `Movies.CatalogVersion` for optimistic concurrency. Catalog and cast edits update the token so a stale write can be detected.

[EF model snapshot](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Data/Migrations/MovieDbContextModelSnapshot.cs) · [EF mappings](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Data/MovieDbContext.cs)
