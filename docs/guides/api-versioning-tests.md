# Integrationstester för API-versionering

## HTTP-kontrakt och kompatibilitet

`MovieVersionReadTests` förbereder tre filmer i en tillfällig SQL Server-databas. Testet frågar sedan efter samma filtrerade sida via alla tre URL:erna.

```mermaid
sequenceDiagram
    participant Test as MovieVersionReadTests
    participant App as WebApplicationFactory och ASP.NET Core
    participant SQL as Tillfällig SQL Server-databas
    Test->>SQL: Spara två filmer från 2024 och en från 2023
    loop Äldre URL, v1 och v2
        Test->>App: GET med year=2024, page=2 och pageSize=1
        App->>SQL: Filtrera, räkna och hämta sidan
        App-->>Test: HTTP-svar i versionens format
    end
    Note over Test: Kontrollera samma film, totalItems=2 och metadata på rätt plats
```

## Vad varje test verifierar

```mermaid
flowchart LR
    Actor["ActorsApiTests"] --> ActorCheck["Samma aktör och samma 404 via båda URL:erna"]
    Read["MovieVersionReadTests"] --> ReadCheck["Samma filtrerade sida, olika svarskontrakt"]
    Read --> Routing["Ogiltig sidparameter ger 400 och okänd version ger 404"]
    Write["MovieVersionWriteTests"] --> Location["201 och en Location som går att följa i samma version"]
    Write --> Rules["V2-validering och dubblettkontroll över versionsgränsen"]
    Swagger["ApiTests"] --> Schemas["Swagger erbjuder v1 och v2 med respektive JSON-schema"]
```

Ett direkt anrop till controllern kan kontrollera vilka värden den överlämnar för att bygga `Location`. HTTP-testet kontrollerar även att ASP.NET Core bygger rätt URL och att klienten kan följa den till filmen som sparades. Testet verifierar anonym skapning i kurskonfigurationen. De två befintliga bearer-testerna är markerade som överhoppade.

Se [API-versioneringens rutter och kontrakt](api-versioning.md).
