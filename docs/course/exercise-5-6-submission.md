## Sammanfattning för Övning 5-6 - MovieAPI och API Versioning.

Jag har GitHub Actions som automatiserar byggen och testkörningar, och DocFX genererar och publicerar projektdokumentationen.

Jag lade också till API-versionering med separata Swagger-beskrivningar för v1 och v2. Det gjorde det möjligt att ändra formatet för listning och skapande av filmer i v2 samtidigt som befintliga klienter kunde fortsätta använda sina ursprungliga anrop. Jag utökade dessutom datamodellen så att en film kan tillhöra flera genrer och ha en valfri innehållsklassificering.

Mycket kunde jag göra eftersom jag valde att prova att använda AI agent på ett strukturerat sätt med tickets i backlogs, TDD, atomic commits,  beslut i ADR, dokumentation och förklarningar, Mermaid diagram och PRs.

Eftersom jag ville ha en UI snabbt så lät jag AI implementera ett Blazor-gränssnitt för filmkatalogen. Besökare kan söka efter filmer, sortera och bläddra i katalogen samt läsa filmdetaljer, rollbesättning och recensioner. Redaktörer loggar in ett knapptryck\* och kan skapa, redigera och ta bort filmer, ändra rollbesättningen och registrera nya skådespelare direkt i formuläret. Blazor och API:et delar servicelager, så att samma affärsregler gäller i båda gränssnitten.

\*Jag fick inte igång Microsoft Entra auth så fejkade detta. Det finns kvar som todo.

# Del 10 – Tester och Reflektion

**Tester**:\
Många testfall skapade av AI i seperata testprojekt.

Inklusive unit tests, integration test och API versioning tests.

*The full Release suite passed against local SQL Server with 31 unit tests and 225 integration tests passing.*

**Reflektion**

- Hur skiljer sig detta från tidigare övningar?

Det är en mycket svårare och verkligare uppgift.\
Det finns många abstraktionslager som man får hålla koll på, precis som system på medelstora eller större bolag. Det var kul att tänka till mer även om jag använde mycket AI.

- Vad är fördelarna med flerlagerarkitektur?

Fördelarna är att det blir ett skalbart och testbart system. Varje lager är i princip självständig och kan bytas ut när omständigheter ändras. De kan också testas för sig själv och såklart med integrations- eller systemtester.

- Hur kan du använda detta i ett riktigt projekt?

I ett riktigt projekt som ska leva länge och användas av flera teams, så hade olika teams kunnat ansvara för olika lager. Dessa plattform teams skulle hjälpa produktteams att leverera features.

Affärsverksamheten skulle leva i Core.
k
---

## Diagrams

### Shared service layer

Both entry points use the movie catalog service. Its persistence contracts live in Core, and Data implements them against SQL Server. [Architecture overview](../architecture/overview.md)

```mermaid
flowchart LR
    Blazor[Blazor catalog] --> Catalog[MovieCatalog]
    API[Movie API controllers] --> Manager[IServiceManager]
    Manager --> Catalog
    Catalog --> Contract[IUnitOfWork contract in Core]
    Data[UnitOfWork in Data] -. implements .-> Contract
    Data --> Database[(SQL Server)]
```

### Movie API versions

The versions share catalog operations and expose different HTTP contracts for listing and creating movies. [API versioning decision](../ADR/ADR-05-API-Versioning.md)

```mermaid
flowchart LR
    Swagger[Swagger UI] --> V1[OpenAPI v1]
    Swagger --> V2[OpenAPI v2]
    V1 --> List1["List: JSON array and X-Pagination header"]
    V1 --> Create1["Create: flat year and duration fields"]
    V2 --> List2["List: items and pagination in the JSON body"]
    V2 --> Create2["Create: nested release object"]
```

### Movies and genres

Each row in MovieGenres links one movie to one genre. The join table lets a movie have several genres and a genre appear on several movies. [Database diagram](../architecture/database-erd.md)

```mermaid
erDiagram
    Movies ||--o{ MovieGenres : has
    Genres ||--o{ MovieGenres : classifies
```
