# ADR 03 · Pagination metadata

## Context

Existing API list clients deserialize a JSON array. Paging introduces another set of values clients need to navigate, including the total number of filtered matches. An envelope such as `{ "items": [...], "totalItems": 100 }` would change the response shape for those clients.

## Decision

Keep the JSON array and return page metadata in the `X-Pagination` response header. The API reports `totalItems` after applying filters, the requested one-based `currentPage`, `totalPages`, and the effective `pageSize` after applying the size cap. The default size is 10 and the maximum is 100. A page beyond the last still reports the filtered totals with an empty array.

## Consequences

For the v2 movie list contract, see [ADR 05 · API versioning](ADR-05-API-Versioning.md).

Clients can continue reading the body as an array. Clients that render page controls must also read and parse the header. Check the first and last pages, filtering, and the size cap with the [pagination practice guide](../guides/pagination-practice.md).
