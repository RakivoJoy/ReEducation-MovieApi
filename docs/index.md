# Movie API

Browse the same movie catalog through Blazor and a versioned REST API. Both run in one ASP.NET Core host and use the same Identity session.

## Try it locally

[Set up SQL Server and start the host](guides/local-development.md). For a classroom demonstration, [compare User and Moderator access](guides/teacher-demo.md) without saving a change.

## Follow a request

[Two editors compete for the last cast slot](architecture/cast-assignment-sequence.md). Follow the POST from the controller to SQL Server and see why the second request returns 409.

Use the [architecture overview](architecture/overview.md) to locate the projects, the [C# reference](api/toc.yml) to inspect their public types and the [test guide](guides/test-rationale.md) to see which failures the integration tests exercise.
