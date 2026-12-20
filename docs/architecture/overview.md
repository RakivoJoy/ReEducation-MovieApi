# Movie API architecture

One ASP.NET Core host serves the REST API and Blazor catalog. Try the [teacher demo](../guides/teacher-demo.md) to see how one Identity session controls both interfaces.

## Which projects depend on each other?

```mermaid
flowchart TD
    H[MovieApi] --> P[Presentation]
    H --> S[Services]
    H --> D[Data]
    H --> C[Client]
    P --> I[Service.Contracts]
    S --> I
    I --> K[Core]
    D --> K
```

Arrows point to direct project references. Names omit the common `MovieApi.` prefix. Presentation can call a service interface without referencing its implementation. The host knows both sides and [registers them](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/src/MovieApi/Program.cs) at startup.

- **Presentation** binds HTTP inputs and maps service results to responses. **Client** runs the [Blazor cast editor](../ADR/ADR-04-Cast-Editor-Rendering.md) in the browser.
- **Service.Contracts** defines the operations. **Services** applies catalog rules. **Core** holds entities, DTOs and persistence interfaces.
- **Data** implements those interfaces and maps the [catalog tables](database-erd.md). The host owns the separate [Identity context](../ADR/ADR-06-Identity-Storage.md) in the same SQL Server database.

## What happens at runtime?

First [check the caller’s permissions](identity.md). Then trace [the controller’s dependencies](application-uml.md) and [two requests for the last cast slot](cast-assignment-sequence.md). For another concurrency strategy, see [atomic JSON Patch](../ADR/ADR-02-Atomic-Movie-Patch.md).
