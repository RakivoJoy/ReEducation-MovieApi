# Requirements and Architecture Decisions

Start with the [architecture overview](architecture/overview.md) for MovieApi's request path, UML diagrams, and SQL Server schema. The [DocFX site](index.md) provides the generated C# API reference. Follow the [DocFX guide](guides/docfx.md) to build it locally or download a PR artifact.

- [Local development and verification](guides/local-development.md)
- [Active backlogs](backlog/)
- [Archived backlogs](backlog/archive/)
- [C# comments guide](guides/csharp-comments.md)
- [Mermaid guide](guides/mermaid.md)
- [ADR 01 · Unique movie titles](ADR/ADR-01-Unique-Movie-Titles.md)
- [ADR 02 · Atomic movie PATCH](ADR/ADR-02-Atomic-Movie-Patch.md)
- [ADR 03 · Pagination metadata](ADR/ADR-03-Pagination-Metadata.md)
- [ADR 04 · Cast editor rendering](ADR/ADR-04-Cast-Editor-Rendering.md)
- [ADR 05 · API versioning](ADR/ADR-05-API-Versioning.md)

Document API requirements and their acceptance criteria here.

- **Root README** covers the project overview, essential setup, and links to detailed documentation.
- **Decision records** in `docs/ADR/ADR-XX-Topic.md` capture the context, decision, and consequences. Include a short verification example where it helps explain the decision. Link a superseded record to its replacement.
- **Guides** in `docs/guides/` cover repeatable tasks with commands and expected results. For pagination, the ADR explains why the API uses `X-Pagination`. The guide explains how to seed practice data and verify the first and last pages.
