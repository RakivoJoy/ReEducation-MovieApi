# ADR 05 · API versioning

## Context

Movie list clients read a JSON array and the `X-Pagination` header. Movie
creation clients send flat `year` and `duration` fields and use the returned
`Location` to retrieve the resource. Changing either JSON shape at the
existing URLs would break those clients.

## Decision

Use explicit URL versions for the versioned actor and movie endpoints. The
unversioned routes continue to serve their original contracts. V1 preserves
those contracts. V2 puts list metadata under `pagination` alongside `items`
and accepts a required `release` object for movie creation. The existing
query and creation services serve both versions.

Each movie creation endpoint links to a detail URL in the version the caller
used. In development, Swagger UI exposes one OpenAPI document per version.

## Consequences

Clients can migrate one operation at a time. API integration tests compare
the list contracts, follow creation links, and verify that the published
schemas match each version. The [pagination metadata decision](ADR-03-Pagination-Metadata.md)
continues to apply to unversioned and v1 list endpoints.

See the [API versioning diagrams](../guides/api-versioning.md) and
[integration test diagrams](../guides/api-versioning-tests.md).
