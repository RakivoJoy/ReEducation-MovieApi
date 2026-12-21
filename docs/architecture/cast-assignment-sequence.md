# Who gets the last cast slot?

A documentary has nine cast members. Two [authorized editors](identity.md) each add a different actor using `POST /api/movies/{movieId}/actors/{actorId}` with a body such as `{"role":"Narrator"}`.

## Where does the limit come from?

<xref:MovieApi.Controllers.MoviesController> calls `services.Movies.AssignRoleAsync` through <xref:MovieApi.Service.Contracts.IMovieService>. Its implementation, <xref:MovieApi.Services.MovieCatalog>, passes a rule to `work.CastAssignments` so the repository can evaluate the current genres under lock.

```csharp
genres => IsDocumentary(genres)
    ? DocumentaryCastLimit
    : null
```

## Why does the second request get 409?

```mermaid
sequenceDiagram
    participant A as Request A
    participant DB as SQL Server
    participant B as Request B
    A->>DB: Lock movie
    DB-->>A: 9 cast members
    B->>DB: Request same lock
    A->>DB: Insert and commit
    DB-->>A: Saved
    DB-->>B: Lock granted
    B->>DB: Count cast
    DB-->>B: 10 cast members
```

<xref:MovieApi.Data.CastAssignmentRepository> uses a transaction-owned `sp_getapplock` keyed by movie ID so the second writer counts after the first commits. A returns 201. B returns `LimitReached` without inserting a row.

In `ConcurrentCastAssignmentsCompeteForTheTenthDocumentarySlot`, the test pauses A before saving to force the overlap. A separate concurrency token, `CatalogVersion`, guards against other edits that bypass this lock.

## How does the controller map results?

| Result | HTTP response | Meaning |
| --- | --- | --- |
| `Created` | 201 Created | A new cast link was inserted. |
| `Updated` | 204 No Content | The null role on an existing link was filled. |
| `ResourceMissing` | 404 Not Found | The movie or actor was missing or deleted during the assignment. |
| `RoleAlreadyAssigned` | 409 Conflict | The existing link already had a role, or an insert collided with an existing link. |
| `LimitReached` | 409 Conflict | The new link would exceed the movie's cast limit. |
| `MovieChanged` | 409 Conflict | The movie still exists after an optimistic concurrency conflict. |

[Controller](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Presentation/Controllers/MoviesController.cs) · [Movie catalog](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Services/MovieCatalog.cs) · [Repository](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi.Data/CastAssignmentRepository.cs) · [Cast API tests](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/tests/MovieApi.IntegrationTests/CastApiTests.cs)
