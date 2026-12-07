# Assign a role to a movie cast member

```mermaid
sequenceDiagram
    participant Client
    participant Controller as MoviesController
    participant Catalog as MovieCatalog
    participant Repository as CastAssignmentRepository
    participant DB as SQL Server via MovieDbContext

    Client->>Controller: POST /api/movies/{movieId}/actors/{actorId}
    Controller->>Catalog: AssignRoleAsync via IServiceManager.Movies
    Catalog->>Repository: AssignRoleAsync via IUnitOfWork.CastAssignments
    Note over Catalog,Repository: MovieCatalog supplies the genre-based cast limit
    Repository->>DB: Begin transaction and acquire exclusive lock for this movie
    Repository->>DB: Read movie with genres and check actor existence
    alt Movie or actor is missing
        Note over Repository: ResourceMissing
    else Both exist
        Repository->>DB: Look up cast link
        alt Link already has a role
            Note over Repository: RoleAlreadyAssigned
        else New link or null role
            opt New link and a cast limit applies
                Repository->>DB: Count existing cast links
            end
            alt New link would exceed the cast limit
                Note over Repository: LimitReached
            else Assignment can proceed
                Repository->>DB: Save new link or role and advance CatalogVersion
                alt Save succeeds
                    Repository->>DB: Commit transaction
                    Note over Repository: Created for a new link or Updated for an existing link
                else Optimistic concurrency conflict
                    Repository->>DB: Check whether movie still exists
                    Note over Repository: MovieChanged if present or ResourceMissing if deleted
                else Primary-key violation
                    Note over Repository: RoleAlreadyAssigned
                else Foreign-key violation
                    Note over Repository: ResourceMissing
                end
            end
        end
    end
    Note over Repository,DB: Dispose transaction and release lock
    Repository-->>Catalog: CastAssignmentResult
    Catalog-->>Controller: CastAssignmentResult
    Controller-->>Client: HTTP response
```

The flow starts after request validation. SQL Server serializes calls to this repository for the same movie with a transaction-owned application lock. A new link counts toward the documentary limit of 10 cast members. Filling an existing null role leaves the cast count unchanged. Updating `CatalogVersion` detects conflicts with other movie and cast edits.

| Result | HTTP response | Meaning |
| --- | --- | --- |
| `Created` | 201 Created | A new cast link was inserted. |
| `Updated` | 204 No Content | The null role on an existing link was filled. |
| `ResourceMissing` | 404 Not Found | The movie or actor was missing or deleted during the assignment. |
| `RoleAlreadyAssigned` | 409 Conflict | The existing link already had a role, or an insert collided with an existing link. |
| `LimitReached` | 409 Conflict | The new link would exceed the movie's cast limit. |
| `MovieChanged` | 409 Conflict | The movie still exists after an optimistic concurrency conflict. |

[Controller](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Presentation/Controllers/MoviesController.cs) · [Movie catalog](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Services/MovieCatalog.cs) · [Repository](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Data/CastAssignmentRepository.cs) · [Cast API tests](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/tests/MovieApi.IntegrationTests/ActorAndCastApiTests.cs)
