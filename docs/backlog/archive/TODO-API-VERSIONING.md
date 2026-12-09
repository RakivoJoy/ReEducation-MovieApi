# Movie API versioning backlog

The three backend course exercises were completed on `feature/api-versioning`.
The versioned endpoints use explicit URL segments and the original public URLs
remain available. The exercises share the current services and database schema.
See the [API versioning decision](../../ADR/ADR-05-API-Versioning.md).

## Prioritization

[ICE](../../templates/ICE-BACKLOG.md) multiplies Impact, Confidence, and Ease, each
scored from 1 to 10. Ready means the ticket can start after backlog approval.
Blocked means a prerequisite ticket must be completed first.

| ID | Level | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | --- | ---: | ---: | ---: | ---: | --- |
| AV-01 | Basic | Add a v1 actor read route | 7 | 9 | 9 | 567 | Done |
| AV-02 | Intermediate | Version the movie list response | 9 | 8 | 7 | 504 | Done |
| AV-03 | Complex | Version movie creation and resource links | 9 | 8 | 5 | 360 | Done |

## Backlog items

### AV-01 Add a v1 actor read route

Use ordinary ASP.NET Core attribute routing to expose the existing actor read
action under a versioned URL. This introduces explicit version selection with one
read endpoint and one representation.

**Acceptance criteria**

- [x] `GET /api/v1/actors/{id}` and `GET /api/actors/{id}` invoke the same action and return equivalent actor JSON for a known ID.
- [x] Both routes return HTTP 404 for an unknown ID. Integration tests cover both outcomes.

**Completion**

Verified in `ActorsApiTests` at `e90371b`. The Release solution suite passed
239 tests with two existing classroom authorization tests skipped.

### AV-02 Version the movie list response

Requires AV-01. Use `Asp.Versioning` for MVC URL-segment selection and bring the
actor read route under the same conventions. Reuse the movie list query and its
paging result across versions.

**Acceptance criteria**

- [x] `GET /api/v1/movies` and the existing `GET /api/movies` return the current JSON array and `X-Pagination` header.
- [x] `GET /api/v2/movies` returns an object with `items` and `pagination`. The body metadata contains `totalItems`, `currentPage`, `totalPages`, and `pageSize`.
- [x] Integration tests compare the same filtered page across all three URLs, verify invalid paging and unsupported URL versions, and rerun the AV-01 compatibility checks.

**Completion**

Verified in `MovieVersionReadTests` and `ActorsApiTests`. The Release solution
suite passed 244 tests with two existing classroom authorization tests skipped.

### AV-03 Version movie creation and resource links

Requires AV-02. Add a v2 creation request DTO that moves `year` and `duration`
into a required `release` object. Validate the v2 request at the API boundary
and map it to the existing creation service. Use the existing read service for
versioned detail routes.

**Acceptance criteria**

- [x] `POST /api/movies` and `POST /api/v1/movies` accept the original request shape. `POST /api/v2/movies` accepts the new shape and returns HTTP 400 when `release`, `release.year`, or `release.duration` is missing.
- [x] All three POST routes follow the existing authorization behavior and share the movie creation rules. Integration tests verify anonymous creation in the current classroom configuration and duplicate-title rejection across versions.
- [x] Each POST returns HTTP 201 and a followable `Location` for the newly created movie. The legacy route points to `/api/movies/{id}`, and explicit versions point to `/api/v1/movies/{id}` or `/api/v2/movies/{id}` respectively.
- [x] The development Swagger UI exposes v1 and v2 OpenAPI documents. Each describes its own movie-list response and creation request schema.

**Completion**

Verified in `MovieVersionWriteTests` and `ApiTests`. The repository's
`scripts/verify.ps1` passed the Release build and all 256 executed tests
(31 unit and 225 integration). Two existing classroom bearer authorization
tests remain skipped.

## Verification

Run the relevant integration tests during each ticket and the full solution
test suite before marking it Done. Record results in the ticket's Completion
section. Implement and commit one ticket at a time after approval.
