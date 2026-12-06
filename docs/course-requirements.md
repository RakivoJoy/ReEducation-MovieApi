# Övning 5: MovieAPI – Clean Architecture

## Bygger vidare på Övning 3

I Övning 3 byggde du ett Web API för filmer med direkt åtkomst till `DbContext`, kontroller, entiteter och DTO:er inom ett enda projekt. Nu är det dags att refaktorisera och vidareutveckla projektet genom att dela upp det i en renodlad arkitektur med flera lager.

Syftet är att uppnå följande.

- **Separation of Concerns (SoC)** – varje lager har sitt ansvar.
- **Bättre testbarhet** – olika lager kan testas separat.
- **Skalbarhet** – enklare att utöka systemet med nya funktioner.
- **Återanvändbarhet** – till exempel om man vill byta databas eller UI, eller återanvända logik.

> **Obs!** Entiteten `Movie` kan krocka med projektnamnen nedan. Byt namn på entiteten till exempelvis `VideoMovie` eller ta bort punkterna i projektnamnen.

## Projektstruktur och ansvarsområden

### `Movie.API`

Ansvarar för uppstart och konfiguration.

- Registrera tjänster i Dependency Injection, inklusive AutoMapper och `IServiceManager`.
- Konfigurera och starta applikationen.
- Hantera request pipeline (middleware).

### `Movie.Presentation`

Ansvarar för controllers och exponerar API:ets endpoints.

- Flytta alla controllers hit.
- Hantera HTTP-requests och HTTP-responses.

### `Movie.Services`

Ansvarar för affärslogik.

- Hantera regler för filmer och andra entiteter. I den här övningen är omfattningen begränsad.
- Interagera med Unit of Work och repositories via `IUnitOfWork`.

### `Movie.Contracts`

Definierar gränssnitt för servicelagret, till exempel `IMovieService` och `IActorService`.

### `Movie.Core`

Slår samman `Domain.Model` och `Domain.Contracts` samt gemensamma DTO:er.

- **Entities och DTO:er** (motsvarar `Domain.Models` i det gemensamma projektet) innehåller entiteter som `Movie` och `Actor`, samt DTO:er för requests och responses.
- **Contracts** (motsvarar `Domain.Contracts` i det gemensamma projektet) innehåller gränssnitt för repositories och Unit of Work.

### `Movie.Data`

Implementerar repositories och Unit of Work.

- Hantera dataåtkomst.
- Konfigurera och tillhandahåll AutoMapper-profiler.
- Hantera EF Core-konfiguration och migrationer.

> **Om underlaget:** Projektdiagrammet och exemplet på metadata i svarskroppen saknas i den inklistrade texten. Se [originaltranskriptionen](course-requirements.txt) för den ursprungliga texten.

## Del 1 – Ny projektstruktur

1. Skapa en ny solution eller utöka den befintliga med följande projekt (de gröna i projektdiagrammet).

   - `MovieApi` – API-projekt.
   - `Movie.Core` – entiteter, DTO:er och gränssnitt för repositories.
   - `Movie.Data` – databas, kontext, repositoryimplementationer, AutoMapper, EF-konfiguration och seedning.

2. Lägg till projektberoenden.

   - `MovieApi` refererar till `Movie.Data`.
   - `Movie.Data` refererar till `Movie.Core`.

3. Flytta entiteter, DTO:er och gränssnitt från tidigare övning till `Movie.Core`.
4. Flytta databaslogik och seedning till `Movie.Data`.
5. Kontrollera att allt fungerar.

## Del 2 – Repositories och Unit of Work

1. Skapa mappen `DomainContracts` i `Movie.Core` och gränssnittet `IMovieRepository`. Exemplet är en utgångspunkt som ni behöver uppdatera under övningen.

   ```csharp
   public interface IMovieRepository
   {
       Task<IEnumerable<Movie>> GetAllAsync();
       Task<Movie> GetAsync(int id);
       Task<bool> AnyAsync(int id);
       void Add(Movie movie);
       void Update(Movie movie);
       void Remove(Movie movie);
   }
   ```

2. Skapa mappen `Repositories` i `Movie.Data`. Implementera `IMovieRepository` i `MovieRepository` och injicera `MovieContext` i konstruktorn.
3. Upprepa samma steg för övriga repositories och deras implementationer.
4. Skapa gränssnittet `IUnitOfWork` i `Movie.Core.DomainContracts` och ta med det du behöver. Exempel:

   ```csharp
   public interface IUnitOfWork
   {
       IMovieRepository Movies { get; }
       IReviewRepository Reviews { get; }
       IActorRepository Actors { get; }
       Task CompleteAsync();
   }
   ```

5. Implementera `IUnitOfWork` i klassen `UnitOfWork` i `Movie.Data.Repositories`. Injicera `MovieContext` i konstruktorn och implementera egenskaperna och `CompleteAsync()`.
6. Registrera `UnitOfWork` i `Program.cs`.

   ```csharp
   builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
   ```

   Fundera på varför just `AddScoped` används.

## Del 3 – Integrera `IUnitOfWork` i controllers

1. Se till att allt fungerar som innan.

## Del 4 – Service Contracts och implementation

1. I `Movie.Service.Contracts`:

   - Skapa gränssnitt för varje tjänst, till exempel `IMovieService`, `IReviewService` och `IActorService`.
   - Skapa ett övergripande `IServiceManager` med en egenskap för varje gränssnitt.

2. I `Movie.Services`:

   - Implementera varje tjänst.
   - Injicera `IUnitOfWork` och använd AutoMapper eller manuell mappning.
   - Skapa `ServiceManager` som returnerar instanser av varje tjänst.

3. Controllers anropar enbart `IServiceManager`, ej `DbContext`, Unit of Work eller AutoMapper.

## Del 4 – Paging och metadata

1. Alla endpoints som returnerar listor, till exempel filmer och skådespelare, ska stödja paginering.

   | Query-parameter | Standardvärde | Maxvärde |
   | --- | ---: | ---: |
   | `pageSize` | 10 | 100 |
   | `page` | 1 | |

   - Klienten kan ange sidstorlek och sida med exempelvis `?pageSize=20&page=3`.
   - Om klienten begär fler än 100 objekt, till exempel `pageSize=110`, begränsar API:et sidstorleken till 100.
   - Samla gärna parametrarna i en modell. Ange `[FromQuery]` på parametern för att binda modellen från query-strängen.
   - Utöver DTO:erna ska API:et inkludera metadata.

     | Fält | Innehåll |
     | --- | --- |
     | `totalItems` | Totalt antal objekt |
     | `currentPage` | Nuvarande sida |
     | `totalPages` | Totalt antal sidor |
     | `pageSize` | Nuvarande sidstorlek |

   - Metadata kan ligga i svarskroppen eller i svarshuvudet `X-Pagination`.

2. Skapa en starkt typad modell, exempelvis `PagedResult<T>`.

## Del 5 – Normalisering

Gäller om normaliseringen ej gjordes i Övning 3.

1. Normalisera genre till en egen tabell. En film har en genre. En genre kan finnas i många filmer.
2. Seeda några genrer. `Documentary` är obligatorisk.
3. När du skapar en `Movie` måste du knyta filmen till en befintlig `Genre`.
4. Om genren saknas, returnera Problem Details med information om varför det inte gick bra.

## Del 6 – Affärsregler

Hitta gärna på fler regler.

1. En film får ha högst 10 recensioner.
2. En skådespelare får inte tilldelas samma film två gånger.
3. Budgeten får inte vara negativ.
4. En film får ha högst 5 recensioner om den är äldre än 20 år.

   **Valfri extrauppgift.** Skriv en tjänst som kontrollerar detta var tionde minut och tar bort de äldsta recensionerna om en film som precis blivit 20 år har för många recensioner.

5. En dokumentärfilm får inte ha fler än 10 skådespelare och en budget över en miljon.
6. Det får inte finnas fler än en film med samma namn.

## Del 7 – Implementera PATCH för `Movie`

1. Det ska gå att uppdatera både en `Movie` och dess `MovieDetails` partiellt i samma endpoint.
2. Implementera det med ett patchdokument.

## Del 8 – Servicelager

1. Lägg till följande projekt (de gula i projektdiagrammet).

   - `Movie.Services` – affärslogik, mappning, implementationer av tjänster och `ServiceManager`.
   - `Movie.Service.Contracts` – gränssnitt för tjänster.
   - `Movie.Presentation` – controllers och API-exponering.

2. Uppdatera projektreferenserna enligt projektdiagrammet.
3. Implementera serviceklasserna. Felhantering kommer i nästa del.
4. Bryt ut gränssnitten, eller börja med gränssnitten och implementera klasserna efteråt.
5. Registrera tjänsterna i DI.
6. Använd tjänsterna i controllers.
7. Controllers får inte referera till kontext, Unit of Work eller AutoMapper.
8. Kontrollera att allt fungerar precis som innan.

## Del 9 – Felhantering

Hantera fel djupare ned i applikationen.

1. Där har ni ej tillgång till `NotFound()` och `BadRequest()` från `ControllerBase`.
2. Hantera fel med en egen returtyp eller en egen middlewarekomponent. Ni kan även testa båda varianterna på olika controllers.
3. Använd fortsatt korrekta statuskoder vid fel, exempelvis:

   - `406 Not Acceptable`
   - `404 Not Found`
   - `400 Bad Request`

4. Använd fortfarande Problem Details vid fel.

## Del 10 – Tester och reflektion

1. Implementera minst tre enhetstester för servicelagret.
2. Reflektera över följande frågor.

   - Hur skiljer sig detta från tidigare övningar?
   - Vilka är fördelarna med flerlagerarkitektur?
   - Hur kan du använda detta i ett riktigt projekt?

## Del 11 – Valfri fördjupning

Testa något ni sett i E-L eller gått igenom under kursen. Det är helt valfritt vad ni lägger till.

Lycka till!
