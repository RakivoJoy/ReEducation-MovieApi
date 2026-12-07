# Application Code

The [MovieApi solution](../MovieApi.slnx) contains these application projects.

| Project folder | Responsibility |
|---|---|
| [MovieApi](MovieApi/) | ASP.NET Core entry point, dependency registration, and server-rendered Blazor UI. |
| [MovieApi.Client](MovieApi.Client/) | Blazor WebAssembly components that run in the browser. |
| [MovieApi.Core](MovieApi.Core/) | Domain entities, DTOs, and persistence interfaces. |
| [MovieApi.Data](MovieApi.Data/) | EF Core context, repository implementations, SQL Server migrations, and seed data. |
| [MovieApi.Presentation](MovieApi.Presentation/) | HTTP API controllers. |
| [MovieApi.Service.Contracts](MovieApi.Service.Contracts/) | Interfaces for application services. |
| [MovieApi.Services](MovieApi.Services/) | Application service implementations and business rules. |

See the [architecture overview](../docs/architecture/overview.md) for diagrams and [tests](../tests/README.md) for the test projects.
