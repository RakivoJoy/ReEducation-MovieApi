# Tests

- `MovieApi.UnitTests` covers deterministic logic in isolation.
- `MovieApi.IntegrationTests` exercises HTTP routes and middleware through an in-memory ASP.NET Core host.

Group related behavior into files with 4–15 declared tests. Count an xUnit theory as one test method even when it runs several data rows. Fixtures and helpers do not count toward the range.

See the [integration test rationale](../docs/guides/test-rationale.md) for what the concurrency and edge-case tests verify.

Run both xUnit projects from the repository root with `dotnet test MovieApi.slnx -c Release`. See [local verification](../docs/guides/local-development.md#run-verification) for SQL Server and CI setup.
