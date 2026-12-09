# API-versionering i Movie API

## Aktörsrutter

Båda URL:erna använder samma action och samma `ActorDto`. En saknad aktör ger HTTP 404 via båda rutterna.

```mermaid
flowchart LR
    Legacy["GET /api/actors/{id}"] --> Action["ActorsController.GetActor"]
    V1["GET /api/v1/actors/{id}"] --> Action
    Action --> Service["services.Actors.FindAsync"]
    Service --> Result["200 ActorDto eller 404"]
```

## Filmlistans svar

Samma tjänst filtrerar och sidindelar filmerna. Controllern formar HTTP-svaret för respektive version.

```mermaid
flowchart TD
    Legacy["GET /api/movies"] --> V1Action["MoviesController.GetMovies"]
    V1["GET /api/v1/movies"] --> V1Action
    V2["GET /api/v2/movies"] --> V2Action["MoviesV2Controller.GetMovies"]
    V1Action --> Query["services.Movies.ListAsync"]
    V2Action --> Query
    Query --> Page["PagedResult of MovieDto"]
    Page --> V1Body["Äldre URL och v1: JSON-array + X-Pagination"]
    Page --> V2Body["V2: JSON-objekt med items och pagination"]
```

## Skapa en film

Den äldre URL:en och v1 tar emot `year` och `duration` direkt i `MovieCreateDto`. V2 kräver båda fälten i `release`. Efter valideringen använder båda kontrakten samma skapandelogik.

```mermaid
sequenceDiagram
    participant Client as HTTP-klient
    participant API as ASP.NET Core och MoviesController
    participant Catalog as services.Movies
    Client->>API: POST /api/v2/movies med release.year och release.duration
    alt Ogiltig request
        API-->>Client: 400 Problem Details
    else Giltig request
        Note over API: MovieCreateV2Dto mappas till MovieCreateDto
        API->>Catalog: CreateAsync
        alt Titeln finns redan
            API-->>Client: 409 Conflict
        else Filmen sparas
            API-->>Client: 201 Created med Location /api/v2/movies/{id}
            Client->>API: GET /api/v2/movies/{id}
            API->>Catalog: FindDetailAsync
            API-->>Client: 200 MovieDetailDto
        end
    end
```

Den äldre POST-rutten länkar till `/api/movies/{id}` och v1 länkar till `/api/v1/movies/{id}`. Se [ADR 05](../ADR/ADR-05-API-Versioning.md) och [testerna för API-versioneringen](api-versioning-tests.md).
