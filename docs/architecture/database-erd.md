# SQL Server entity-relationship diagram

```mermaid
erDiagram
    Movies ||..o| MovieDetails : has
    Movies ||..o{ Reviews : receives
    Movies ||--o{ MovieActor : has
    Actors ||--o{ MovieActor : joins
    Movies ||--o{ MovieGenres : has
    Genres ||--o{ MovieGenres : classifies

    Movies {
        int Id PK
        nvarchar Title UK "up to 200 characters"
        nvarchar ContentRating "nullable, up to 5 characters"
        uniqueidentifier CatalogVersion "EF Core concurrency token"
    }
    MovieDetails {
        int Id PK
        int MovieId FK, UK
        decimal Budget "19 digits, 4 fractional"
    }
    Reviews {
        int Id PK
        int MovieId FK
        int Rating "1 through 5"
    }
    Actors {
        int Id PK
    }
    MovieActor {
        int MovieId PK, FK
        int ActorId PK, FK
        nvarchar Role "nullable, up to 200 characters"
    }
    Genres {
        int Id PK
        nvarchar Name UK "up to 100 characters"
    }
    MovieGenres {
        int MovieId PK, FK
        int GenreId PK, FK
    }
```

- `IX_Movies_Title` enforces unique titles using the case-insensitive, accent-sensitive collation `Latin1_General_100_CI_AS_SC`. The unique genre name index uses the same collation.
- EF Core uses `Movies.CatalogVersion` for optimistic concurrency. Catalog and cast edits update the token so a stale write can be detected.
- Each details record belongs to one movie. A unique index on `MovieDetails.MovieId` limits each movie to one details record.
- A movie can have zero or more reviews. `CK_Reviews_Rating` enforces the inclusive range from 1 to 5.
- The composite key `MovieActor(MovieId, ActorId)` permits one link per movie and actor. A null role represents a link awaiting a role assignment.
- The composite key `MovieGenres(MovieId, GenreId)` permits one assignment per movie and genre. The movie service requires one or more existing genres on create and edit.
- Deleting a movie cascades to its details, reviews, cast links, and genre assignments. Genre rows are reusable across movies. SQL Server restricts deletion of a genre that is still assigned to a movie.
- Deleting an actor cascades to its cast links.

[EF model snapshot](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Data/Migrations/MovieDbContextModelSnapshot.cs) · [EF mappings](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Data/MovieDbContext.cs)
