# ADR 02 · Atomic movie PATCH

## Context

A client needs to edit selected catalog and details fields in one request. A movie can have several genres, so changing the genre list can change the limits that apply to the existing details and cast.

## Decision

Use the API editor policy and the .NET 10 System.Text.Json JSON Patch library. The endpoint accepts `replace` for explicitly allowed paths and applies each operation to a detached edit DTO. The service validates the resulting genre assignments and details together before staging a single save. Changes to the movie, its genres, or its details all use the movie's catalog version to detect concurrent writes.

## Consequences

Clients can update fields across both records and get one result for the whole request. An invalid document or failed save leaves the movie and its details intact. Clients replace the complete genre array and can create missing details by supplying the object at `/details`. The [manual regression checklist](../guides/manual-regression-tests.md#movie-patch) lists the supported paths and an example.
