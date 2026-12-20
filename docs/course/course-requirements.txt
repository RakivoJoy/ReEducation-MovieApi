Övning 5: MovieAPI – Clean Architecture
Bygger vidare på Övning 3
I Övning 3 byggde du ett Web API för filmer med direkt åtkomst till DbContext, kontroller, entiteter och DTO:s inom ett enda projekt. Nu är det dags att refaktorisera och vidareutveckla projektet genom att dela upp det i en renodlad arkitektur med flera lager.
Syftet är att uppnå:
• Separation of Concerns (SoC) – varje lager har sitt ansvar
•
Bättre testbarhet – Olika lager kan testas separat
•
Skalbarhet – enklare att utöka systemet med nya funktioner
•
Återanvändbarhet – till exempel om man vill byta databas, UI eller återanvända logik
OBS!!! Då ni har en Movie entitet kommer den krock med Projektnamnen nedan. Alternativ
1: Byt namn från Movie till VideoMovie eller liknande. Alternativ: 2 ta bort. i projektnamnen
Projektstruktur och Ansvarsområden
Movie.API
Ansvar: Uppstart och konfiguration.
• Registrera services till Dependency Injection, AutoMapper, IServiceManager och
andra services.
• Konfigurera och starta applikationen.
• Hantera request pipeline (Middleware)
Movie.Presentation
Ansvar: Hantera controllers och exponera API: t endpoints
• Flytta alla Controllers hit.
• Hantera HTTP-request och response
Mobie.Services
Ansvar: Implementera affärslogik.
• Hantera regler för Movies och andra entiteter (Vi kommer inte göra så mycket här). • Interagera med Unit of Work och repositories via IUnitOfWork
Movie.Contracts
Ansvar: Definiera interface för servicelagret.
• Interfaces för services (till exempel, IMovieService, IActorService).
Movie.Core (Sammanslagning av Domain.Model och Domain.Contracts + DTO:s (Shared)
Entities och DTO:s folder (Domain.Models i vårt gemensamma projekt)
Innehåller modell klasser
•
Entiteter: Movie och Actor osv
•
DTO:s för request och response
Contracts folder (Domain.Contracts i vårt gemensamma projekt)
•
Interfaces för repositories och Unit of Work.
Movie.Data
Ansvar: Implementera repositories, Unit of Work och AutoMapper-konfiguration.
•
Hantera dataåtkomst.
•
Konfigurera och tillhandahålla AutoMapper-profile
•
Hantera Configurationen för EF Core
•
Migrationer
Del 1 – Ny Project struktur
1.
Skapa en ny solution eller utöka befintlig med följande projekt (De gröna enititeterna ovan):
•
MovieApi (API-projekt)
•
Movie.Core (Innehåller entiteter, DTO:s och interface för repositories)
•
Movie.Data (Innehåller databas, kontext, repositorieimplementationer, AutoMapperEF konfigurationer, Seed)
2.
Lägg till projektberoenden:
•
MovieApi refererar till: Movie.Data
•
Movie.Data refererar till: Movie.Core
3.
Flytta entiteter, DTO:s och interfaces från tidigare övning till Movie.Core
4.
Flytta databaslogik och seedning till Movie.Data
5.
Kontrollera att allt fungerar
Del 2 – Repositories och Unit of Work
1.
Skapa mappen DomainContracts i Movie.Core och skapa ett interface IMovieRepository (Ni kommer behöva uppdatera den här filen kontinuerligt det här är bara en starting point!!!!):
public interface IMovieRepository
{
Task<IEnumerable<Movie>> GetAllAsync();
Task<Movie> GetAsync(int id); Task<bool> AnyAsync(int id); void Add(Movie movie); void Update(Movie movie); void Remove(Movie movie); }
2.
Skapa foldern Repositories i Movie.Data. Implementera MovieRepository som implementerar IMovieRepository. Injicera MovieContext i konstruktorn och implementera metoderna.
3.
Upprepa samma steg för andra typer av repositories och dess motsvarande implementationer.
4.
Skapa ett interface IUnitOfWork i Movie.Core.DomainContracts ta med du tycker behövs nedan är ett exempel:
public interface IUnitOfWork
{
IMovieRepository Movies { get; }
IReviewRepository Reviews { get; }
IActorRepository Actors { get; } Task CompleteAsync(); }
5.
Skapa UnitOfWork i Movie.Data.Repositories som implementerar IUnitOfWork. Injicera MovieContext i konstruktorn. Implementera egenskaperna och CompleteAsync().
6.
Registrera UnitOfWork i Program.cs:
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
Fundera varför just AddScoped?
Del 3 – Integrera IUnitOfWork I controllers
1. Se till att allt fungerar som innan
Del 4 – Service Contracts och Implementation
1.
I Movie.Service.Contracts:
o
Skapa interfaces för varje service, till exempel IMovieService, IReviewService, IActorService
o
Skapa ett övergripande IServiceManager med properties för varje interface
2.
I Movie.Services:
o
Implementera varje service
o
Injicera IUnitOfWork och använd AutoMapper eller manuell mappning
o
Skapa ServiceManager som returnerar instanser av varje service
3.
Controllers anropar enbart IServiceManager, ej DbContext, UnitOfWork eller AutoMapper
Del 4 – Paging och Metadata
1.
Alla endpoints som returnerar listor (till exempel filmer, skådespelare) ska ha:
o
Query-parametrar pageSize (default: 10, max: 100) och page (default: 1)
o
Klienten ska specificera detta genom en queryparameter, exempelvis ?pageSize=20?page=3.
o
Pagesize: default: 10, max: 100 och page: default: 1
o
API: et ska med andra ord maximalt returnera 100 objekt per förfrågan. Om klienten begär fler än 100 objekt (till exempel pageSize=110), ska API: et i stället returnera 100 objekt, eftersom detta är det maximala stödet. •
o
Om klienten inte anger någon specifik pageSize, ska API: et använda en standardstorlek för antalet objekt som returneras (10 objekt per sida).
o
Tips skapa ett objekt i stället för att försöka binda på massa olika separata värden. Exempelvis: pagesize, pagenumber osv wrappa dessa i ett objekt. Kom ihåg när modelbindern försöker binda till ett objekt från en querystring behöver ni sätta [FromQuery] manuellt på objektet för att det ska fungera att binda.
o
Utöver själva objekten (DTO:er) ska API:et inkludera följande metadata:
o
Totalt antal objekt (totalItems). o Nuvarande sida (currentPage). o Totalt antal sidor (totalPages).
o
Nuvarande sidstorlek (pageSize).
Denna information kan antingen läggas i responsets body eller i headers (tänk som med location header men här sätter ni ”X-Pagination” som nyckel och metadata som value).
Exempel nedan för i bodyn:
2.
Skapa en PagedResult<T> modell eller liknande så ni har en hårt typad model att arbeta med!
Del 5 - Normalisering (om inte tidigare redan gjorts i övning 3)
1.
Normalisera genre till en egen tabell. En film har en genre. En genre kan finnas i många filmer.
2.
Seeda ett par olika genres (Documentary är obligtorisk)
3.
När du skapar en Movie måste du knyta en film till en befintlig Genre
4.
Om genren inte finns skicka ett felmeddelande som en Problemdetails med information om varför det inte har gått bra.
Del 6 – Affärsregler (Hitta gärna på fler )
1.
En film får max ha 10 recensioner
2.
En skådespelare får inte tilldelas samma film två gånger
3.
Budget får inte vara negativt
4.
En film får max ha 5 recensioner om den är äldre än 20år (Extra ej obligatoriskt skriv en service som var 10e minut kontrollerar detta och om för många recensioner på de filmer som precis blivit 20år tar bort de äldsta)
5.
En Dokumentär film får inte ha fler än 10 skådespelare och en budget över en miljon
6.
Det får inte finnas fler än en film med samma namn.
Del 7 – Implementera Patch för Movie
1.
Det ska gå att partiellt uppdatera både en Movie och dess MovieDetails samtidigt i samma endpoint
2.
Ska implementeras med Patchdocument
Del 8 – Servicelager (Gula projekten i bilden)
1.
Lägg till:
o
Movie.Services (Affärslogik, Mappnig, Implementationen av Services och ServiceManager)
o
o Movie.Service.Contracts (Interfaces för services)
o
Movie.Presentation (Controllers och API-exponering)
2.
Uppdatera projektrefferenser enligt bild, ingen hjälp nu
3.
Implementera Serviceklasser (Felhantering i nästa del)
4.
Bryt ut till interface (eller tvärtom)
5.
Registrera i DI
6.
Använd i controllers!
7.
Det får inte finnas några referenser till Context, UnitOfWork eller Automapper i någon av kontrollerna.
8.
Kontrollera att allt fungerar precis som innan
Del 9 – Felhantering (Nu kommer ni behöva hantera fel djupare ned i applikationen)
1.
Nu har ni inte längre tillgång i NotFound() och BadRequest() som finns definerade i ControllerBase!
2.
Hantera fel med custom return typ alternativt som egen Middleware Component
Välj själva eller testa båda varianterna på olika controllers.
3.
Använd fortsatt korrekta statuskoder vid fel som:
406 not supported
404 not found
400 Badrequest
Osv
4.
Använd fortfarande problemdetails vid fel.
Del 10 – Tester och Reflektion
1.
Implementera minst 3 enhetstester för ditt servicelager
2.
Reflektera över:
•
Hur skiljer sig detta från tidigare övningar?
•
Vad är fördelarna med flerlagerarkitektur?
•
Hur kan du använda detta i ett riktigt projekt?
Del 11 Testa olika saker som ni sett i E-L eller som vi gått igenom!
Helt valfritt vad ni lägger till
Lycka till!