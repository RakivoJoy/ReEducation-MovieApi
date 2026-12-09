# API versioning in Movie API

## Actor routes

Both URLs use the same action and return the same `ActorDto`. Both return HTTP 404 for a missing actor.

```mermaid
flowchart LR
    Legacy["GET /api/actors/{id}"] --> Action["ActorsController.GetActor"]
    V1["GET /api/v1/actors/{id}"] --> Action
    Action --> Service["services.Actors.FindAsync"]
    Service --> Result["200 ActorDto or 404"]
```

## Movie list responses

The same service filters and pages movies. Each controller shapes the HTTP response for its version.

```mermaid
flowchart TD
    Legacy["GET /api/movies"] --> V1Action["MoviesController.GetMovies"]
    V1["GET /api/v1/movies"] --> V1Action
    V2["GET /api/v2/movies"] --> V2Action["MoviesV2Controller.GetMovies"]
    V1Action --> Query["services.Movies.ListAsync"]
    V2Action --> Query
    Query --> Page["PagedResult of MovieDto"]
    Page --> V1Body["Legacy URL and v1 — JSON array and X-Pagination"]
    Page --> V2Body["V2 — JSON object with items and pagination"]
```

## Create a movie

The legacy URL and v1 accept `year` and `duration` directly in `MovieCreateDto`. V2 requires both fields inside `release`. After validation, both contracts use the same creation logic.

```mermaid
sequenceDiagram
    participant Client as HTTP client
    participant API as ASP.NET Core and MoviesController
    participant Catalog as services.Movies
    Client->>API: POST /api/v2/movies with release.year and release.duration
    alt Invalid request
        API-->>Client: 400 Problem Details
    else Valid request
        Note over API: MovieCreateV2Dto maps to MovieCreateDto
        API->>Catalog: CreateAsync
        alt The title already exists
            API-->>Client: 409 Conflict
        else The movie is saved
            API-->>Client: 201 Created with Location /api/v2/movies/{id}
            Client->>API: GET /api/v2/movies/{id}
            API->>Catalog: FindDetailAsync
            API-->>Client: 200 MovieDetailDto
        end
    end
```

The legacy POST route links to `/api/movies/{id}` and v1 links to `/api/v1/movies/{id}`. See [ADR 05](../ADR/ADR-05-API-Versioning.md) and the [API versioning tests](api-versioning-tests.md).
