# MovieAPI Clean Architecture refactor backlog

The source is [Övning 5: MovieAPI – Clean Architecture](../course-requirements.md), pages 1–9. This backlog covers every required Del and gives each phase a runnable PR checkpoint. Implementation requires approval for the individual phase.

## Phase and PR checkpoints

| Phase | Review checkpoint | Exercise sections | Tickets |
| --- | --- | --- | --- |
| 1 | Project split | Del 1 | CA-01–CA-07 |
| 2 | Repository and service boundaries | Del 2, Del 3, Del 4 service contracts, Del 8, Del 9 | CA-08–CA-23, CA-47 |
| 3 | Pagination and genres | Del 4 paging and metadata, Del 5 | CA-24–CA-32, CA-49–CA-50 |
| 4 | Business rules, PATCH, and reflection | Del 6, Del 7, Del 10, with Del 9 error checks | CA-33–CA-44 |
| After Phase 4 | README cleanup and test rationale | Documentation and testing follow-up | CA-51–CA-52 |

### Manual checks

For the classroom walkthrough, the catalog API accepts anonymous writes through Swagger. The live Entra check applies to the Blazor editor pages in this configuration.

- **Phase 1.** Press F5 and open the movie catalog, search, open details, and open Swagger directly. Use a disposable SQL Server database to apply both existing migrations, restart twice, and confirm the demo catalog stays intact.
- **Phase 2.** Run the movie, actor, and review smoke requests in Swagger or an HTTP client. Check an existing read, a missing resource, an invalid request, and the Entra write policy where configured. Check the Blazor details and grid, and exercise an editor form with a configured editor.
- **Phase 3.** Query a list with no paging parameters, then request a filtered page and a pageSize above 100. Inspect X-Pagination. Upgrade a disposable copy of a populated database and verify that each legacy genre becomes an assignment. Create a movie with two existing genres including Documentary, edit its selections, and confirm both genre filters find it before the edit. Verify a request containing an unknown genre leaves the movie and its assignments intact.
- **Phase 4.** Verify ordinary and older-movie review limits, documentary boundaries, and duplicate rejection. PATCH a movie field and a detail field in one authorized request, then send a failing patch and read the movie back to confirm neither change was saved.

At each checkpoint, run the full xUnit suite with the existing Release verification script and share the exact commit, manual steps, and observed outcomes. Mark live Entra checks pending when the tenant is unavailable. Use one reviewed PR per phase by default. Phase 1 starts on `refactor/clean-architecture` from refreshed `origin/main`. For later phases, merge the approved PR, refresh `origin/main`, and branch again. Stop at each phase boundary for approval.

## Design decisions for review

- Keep `MovieApi` as the executable host and Blazor UI. Use `MovieApi.Core`, `MovieApi.Data`, `MovieApi.Service.Contracts`, `MovieApi.Services`, and `MovieApi.Presentation`. The `MovieApi` prefix avoids the exercise’s namespace collision with the `Movie` entity. The host wires up Data, Services, and Presentation. Data depends on Core. Services and Presentation depend on Service.Contracts, which depends on Core.
- A *repository* groups persistence operations for an entity. A *Unit of Work* shares one database context across those repositories and saves their changes together. Follow the exercise’s Del 3 controller integration as an intermediate commit sequence, then route all catalog actions through `IServiceManager` by the end of Phase 2.
- Use manual mapping as allowed in Del 4 service contracts. Put EF Core mapping in Data and DTO mapping close to the query or service that needs it. The PDF also names AutoMapper in the project overview and Del 1. Manual mapping is the proposed interpretation of that overlap.
- Use `X-Pagination` for JSON metadata with `totalItems`, `currentPage`, `totalPages`, and `pageSize`, preserving current response arrays. Paging intentionally changes how many items clients get by default. Use `?pageSize=20&page=3`, with defaults of 10 and 1, plus a cap of 100. Count after filtering and use deterministic ordering before slicing results. Return 400 for nonpositive inputs and an empty array with metadata when the page is past the end.
- A movie has one or more genre assignments. Store them in MovieGenre with a unique (MovieId, GenreId) key. Each assignment references one shared Genre, so a movie has a one-to-many relationship with its assignments and movies and genres have a many-to-many relationship overall. Use a collection of genre names in API and Blazor inputs and outputs. Resolve every name to an existing Genre row, and backfill the old movie genre strings before removing the legacy column. Keep the existing single-name genre query filter and match on membership.
- Use a typed application result to describe validation, missing resources, and conflicts. The HTTP boundary maps it to status codes and *Problem Details*, the structured JSON error format. Preserve the existing split between browser cookie authorization and API bearer authorization.
- Treat the documentary cast and budget limits as independent rules. A movie is subject to both rules whenever Documentary is among its assigned genres. Interpret older than 20 years using the stored release year and the current UTC year. Check existing data before enforcing new constraints, and review any remediation with the owner. Defer the optional job that deletes reviews.
- PATCH uses `PATCH /api/movies/{id:int}` and the existing API editor policy. Apply allowed operations to a request model and validate the combined movie and details state before saving. Use the .NET 10 System.Text.Json package. [ASP.NET Core JSON Patch guidance](https://learn.microsoft.com/en-us/aspnet/core/web-api/jsonpatch?view=aspnetcore-10.0)

### Impact on completed work

CA-29 adds a third migration that backfills reusable assignments from the historical `Movie.Genre` column. The original migrations stay available for clean installs and populated upgrades.

CA-29 through CA-32 replace the scalar DTO contract from CA-03 and update the demo seed data from CA-06. The repository, service, controller, and Blazor boundaries established in Phase 2 carry the new collection contract. The Phase 1 and Phase 2 outcomes describe their respective checkpoints.

## ICE prioritization

Follow the [ICE backlog template](../templates/ICE-BACKLOG.md). **ICE = Impact × Confidence × Ease**, each scored from 1 to 10. Follow phase prerequisites and use scores to prioritize independent work. Ready indicates a ticket that can start as soon as its phase is approved. Later indicates a dependency or optional item.

| ID | Phase | Del | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | --- | --- | ---: | ---: | ---: | ---: | --- |
| CA-01 | 1 | 1 | Record the pre-refactor baseline | 9 | 10 | 9 | 810 | Done |
| CA-02 | 1 | 1 | Move entities into Core | 9 | 9 | 8 | 648 | Done |
| CA-03 | 1 | 1 | Move request and response DTOs into Core | 8 | 9 | 8 | 576 | Done |
| CA-04 | 1 | 1 | Move EF Core context and mappings into Data | 10 | 9 | 7 | 630 | Done |
| CA-05 | 1 | 1 | Relocate SQL Server migrations and design-time commands | 10 | 9 | 6 | 540 | Done |
| CA-06 | 1 | 1 | Move database seeding into Data | 8 | 9 | 7 | 504 | Done |
| CA-07 | 1 | 1 | Update tooling for the new assembly locations | 7 | 8 | 7 | 392 | Done |
| CA-08 | 2 | 2 | Define and implement the movie repository | 10 | 9 | 7 | 630 | Done |
| CA-09 | 2 | 2 | Define and implement the actor repository | 8 | 9 | 8 | 576 | Done |
| CA-10 | 2 | 2 | Define and implement the review repository | 8 | 9 | 7 | 504 | Done |
| CA-11 | 2 | 2 | Encapsulate cast assignment persistence | 9 | 9 | 7 | 567 | Done |
| CA-12 | 2 | 2 | Add the scoped Unit of Work | 10 | 9 | 7 | 630 | Done |
| CA-13 | 2 | 3 | Integrate Unit of Work through the movie controller | 9 | 9 | 7 | 567 | Done |
| CA-14 | 2 | 3 | Integrate Unit of Work through the actor controller | 8 | 9 | 8 | 576 | Done |
| CA-15 | 2 | 3 | Integrate Unit of Work through the review controller | 8 | 9 | 8 | 576 | Done |
| CA-16 | 2 | 4 services, 8 | Create service contracts and ServiceManager | 10 | 9 | 7 | 630 | Done |
| CA-17 | 2 | 4 services, 8 | Route movie and cast actions through services | 10 | 9 | 6 | 540 | Done |
| CA-18 | 2 | 4 services, 8 | Route actor actions through services | 8 | 9 | 8 | 576 | Done |
| CA-19 | 2 | 4 services, 8 | Route review actions through services | 8 | 9 | 7 | 504 | Done |
| CA-20 | 2 | 4 services, 8 | Route Blazor forms and details through services | 9 | 9 | 7 | 567 | Done |
| CA-21 | 2 | 4 services, 8 | Route the Blazor grid through a scoped read operation | 8 | 8 | 6 | 384 | Done |
| CA-22 | 2 | 8 | Move controllers to Presentation | 9 | 9 | 7 | 567 | Done |
| CA-23 | 2 | 9 | Map application failures to Problem Details | 10 | 9 | 7 | 630 | Done |
| CA-47 | 2 | Phase checkpoint | Verify and record the Phase 2 handoff | 9 | 9 | 7 | 567 | Done |
| CA-48 | Phase review | Planning | Review Phase 3 and reassess Phase 4 | 9 | 8 | 8 | 576 | Done |
| CA-24 | 3 | 4 paging | Define pagination inputs and metadata | 9 | 9 | 8 | 648 | Done |
| CA-25 | 3 | 4 paging | Page the movie list in SQL Server | 10 | 9 | 7 | 630 | Done |
| CA-26 | 3 | 4 paging | Page the actor list in SQL Server | 8 | 9 | 8 | 576 | Done |
| CA-27 | 3 | 4 paging | Page reviews for a movie in SQL Server | 8 | 9 | 8 | 576 | Done |
| CA-28 | 3 | 4 paging | Apply list pagination to the retained sample endpoint | 5 | 8 | 8 | 320 | Done |
| CA-29 | 3 | 5 | Add Genre and MovieGenre and migrate existing assignments | 10 | 9 | 5 | 450 | Done |
| CA-30 | 3 | 5 | Seed a reusable set of genres | 8 | 9 | 8 | 576 | Done |
| CA-31 | 3 | 5 | Require existing genres on movie creation | 10 | 9 | 7 | 630 | Done |
| CA-32 | 3 | 5 | Replace genre assignments on edit and update genre reads | 9 | 9 | 7 | 567 | Done |
| CA-49 | 3 | Phase checkpoint | Add a repeatable pagination practice catalog | 8 | 9 | 8 | 576 | Done |
| CA-50 | 3 | Phase checkpoint | Review and rebalance test files | 8 | 9 | 7 | 504 | Done |
| CA-33 | 4 | 6 | Enforce the ordinary review limit | 10 | 9 | 6 | 540 | Done |
| CA-34 | 4 | 6 | Enforce the lower limit for older movies | 9 | 9 | 6 | 486 | Done |
| CA-35 | 4 | 6 | Verify duplicate actor assignment rules | 9 | 9 | 8 | 648 | Done |
| CA-36 | 4 | 6 | Reject negative budgets | 9 | 9 | 8 | 648 | Done |
| CA-37 | 4 | 6 | Limit documentary cast size | 9 | 8 | 6 | 432 | Done |
| CA-38 | 4 | 6 | Limit documentary budgets | 9 | 8 | 7 | 504 | Done |
| CA-39 | 4 | 6 | Enforce unique movie titles | 10 | 9 | 5 | 450 | Done |
| CA-40 | 4 | 7 | Define the protected JSON Patch contract | 9 | 9 | 7 | 567 | Done |
| CA-41 | 4 | 7 | Apply movie and details changes together | 10 | 9 | 5 | 450 | Done |
| CA-42 | 4 | 7, 9 | Verify PATCH failures and concurrency | 9 | 9 | 6 | 486 | Done |
| CA-43 | 4 | 10 | Verify service rules with unit tests | 9 | 10 | 8 | 720 | Done |
| CA-44 | 4 | 10 | Write the exercise reflection and final review guide | 7 | 9 | 8 | 504 | WIP |
| CA-51 | After Phase 4 | Documentation | Streamline the root README and organize detailed documentation | 7 | 9 | 8 | 504 | Done |
| CA-52 | After Phase 4 | Testing | Explain the purpose of complex and edge-case tests | 8 | 9 | 8 | 576 | Done |
| CA-53 | After Phase 4 | Cast rules and Blazor forms | Add cast when creating a movie | 8 | 9 | 6 | 432 | Done |
| CA-54 | After Phase 4 | CA-53 | Edit cast on an existing movie | 9 | 9 | 5 | 405 | Done |
| CA-55 | After Phase 4 | CA-53, CA-54 | Create an actor from the cast editor | 8 | 9 | 6 | 432 | Done |
| CA-56 | After Phase 4 | Documentation | Refresh the architecture overview | 8 | 9 | 8 | 576 | Done |
| CA-57 | After Phase 4 | Documentation | Make the test rationale discoverable | 6 | 10 | 10 | 600 | Done |
| CA-45 | Optional | 6 optional | Explore periodic review-limit enforcement | 4 | 6 | 3 | 72 | Skip |
| CA-46 | Optional | 11 optional | Choose an elective course experiment | 3 | 5 | 5 | 75 | Done |

## Tickets and acceptance criteria

### CA-01 Record the pre-refactor baseline

- [x] Record the Release test result and smoke-test Swagger, a movie detail route, and the anonymous Blazor catalog on the refreshed main baseline.

**Completion**

On bf84277, the Release build passed with zero warnings and all 102 tests passed. Integration tests covered Swagger and movie details. Headless Chrome verified anonymous catalog search, sorting, and paging.

### CA-02 Move entities into Core

- [x] Build with all five entities in MovieApi.Core and no EF Core or ASP.NET Core project dependency from Core. Preserve existing entity names and relationship behavior.

**Completion**

The architecture test verified all five entities now live in Core without ASP.NET Core or EF Core references. The SQL Server relationship and migration tests passed.

### CA-03 Move request and response DTOs into Core

- [x] Existing HTTP payloads, validation messages, omitted versus explicit null ratings, and OpenAPI schemas still pass their tests.

**Completion**

DTO namespaces and JSON fields were preserved. New unit cases cover omitted, null, and supplied rating values. API and Blazor contract tests passed.

### CA-04 Move EF Core context and mappings into Data

- [x] MovieApi.Data references Core and the host references Data. The host resolves the SQL Server context and existing relationships and precision still pass integration tests.

**Completion**

The context and mappings now live in Data. The host still locates the original migration assembly for this step. Focused database and seeding tests passed.

### CA-05 Relocate SQL Server migrations and design-time commands

- [x] EF lists and applies both existing migration IDs with Data as the target and MovieApi as the startup project. A populated database upgrades without an extra migration or data reset.

**Completion**

EF CLI listed both existing migration IDs from Data. SQL Server tests verified fresh application and a populated database upgrade without data loss.

### CA-06 Move database seeding into Data

- [x] The host calls Data for development initialization. Migrations run before seeding, and a second run preserves the existing catalog.

**Completion**

Startup still gates seeding to development. Data now owns migration and idempotent demo initialization. All seeding tests passed before expanding the catalog.

Fresh development catalogs now have five films, including a documentary. Tests verify the additional records and relationships, simultaneous startup, and preservation of an existing catalog.

### CA-07 Update tooling for the new assembly locations

- [x] Verify test host references, EF commands, SQL generation and DocFX API links for moved types. Generated site builds and existing diagrams accurately describe the phase.

**Completion**

The Release verification passed all 107 tests. DocFX resolved the moved API references with zero warnings, generated SQL matched the tracked script, and headless Chrome verified the anonymous catalog. IDE F5 and live Entra remain manual checks.

### CA-08 Define and implement the movie repository

- [x] Core owns IMovieRepository. The Data implementation supports get, list, existence, add, update and remove through an injected scoped context. SQL filtering and detail projections are preserved.

**Completion** The scoped Data repository owns the SQL queries and tracked movie operations. All 107 Release tests passed.

### CA-09 Define and implement the actor repository

- [x] Core owns IActorRepository and SQL Server tests confirm the existing actor list, lookup, create and update behavior.

**Completion** The actor API exercises the scoped repository in SQL Server. All 107 Release tests passed.

### CA-10 Define and implement the review repository

- [x] Core owns IReviewRepository. Data preserves review listing, creation, deletion, and database constraint handling.

**Completion** The review API uses the scoped Data repository, and SQL constraint and concurrent-write tests passed with all 107 Release tests.

### CA-11 Encapsulate cast assignment persistence

- [x] Move join-row access behind a focused contract. Existing tests prove an empty role can be filled and competing assignments cannot overwrite it.

**Completion** The Core contract and scoped Data repository retain the conditional role update and SQL Server race handling. All 107 Release tests passed.

### CA-12 Add the scoped Unit of Work

- [x] Define IUnitOfWork in Core, implement it in Data and register it with AddScoped. Repositories share the same MovieDbContext per scope. CompleteAsync saves changes and a test demonstrates the scope boundary.

**Completion** A SQL Server test verified that CompleteAsync saves changes staged through two repositories in the same scope and that other scopes only read the committed changes. All 108 Release tests passed.

### CA-13 Integrate Unit of Work through the movie controller

- [x] Verify movie reads and writes through the temporary Del 3 wiring, including 201 Location, 404, and concurrent-delete behavior.

**Completion** Movie and cast reads and writes go through the scoped Unit of Work. The existing HTTP tests verified 201 Location, missing resources and concurrent deletes. All 108 Release tests passed.

### CA-14 Integrate Unit of Work through the actor controller

- [x] The actor HTTP scenarios keep their current statuses and payloads while using IUnitOfWork.

**Completion** The actor controller accesses its repository through IUnitOfWork and saves new actors through CompleteAsync. Existing actor status and payload tests passed with all 108 Release tests.

### CA-15 Integrate Unit of Work through the review controller

- [x] The review HTTP scenarios keep their current statuses and payloads while using IUnitOfWork.

**Completion** The review controller accesses its repository through IUnitOfWork. Existing HTTP status and payload tests and SQL constraint tests passed with all 108 Release tests.

### CA-16 Create service contracts and ServiceManager

- [x] MovieApi.Service.Contracts owns movie, actor and review service interfaces and IServiceManager. MovieApi.Services registers a scoped manager with service instances. Enforce the diagram’s dependency direction.

**Completion** Service contracts depend on Core, Services depends on the contracts, and the host registers the scoped manager and service instances. Unit of Work translates EF concurrency failures at the Data boundary. All 108 Release tests passed.

### CA-17 Route movie and cast actions through services

- [x] Movie controller operations use IServiceManager. Existing SQL concurrency and HTTP behavior stay covered, with manual DTO mapping where needed.

**Completion** Movie and cast endpoints use IServiceManager. Movie and cast SQL Server tests passed, including concurrent deletes and competing cast assignments.

### CA-18 Route actor actions through services

- [x] The actor controller uses IServiceManager and retains current HTTP outcomes.

**Completion** Actor endpoints use IServiceManager. SQL Server actor HTTP tests passed with the existing statuses and payloads.

### CA-19 Route review actions through services

- [x] The review controller uses IServiceManager and retains missing-movie, missing-review, and race handling.

**Completion** Review endpoints use IServiceManager. Review and API error tests passed, including missing resources, SQL constraints, and concurrent writes.

### CA-20 Route Blazor forms and details through services

- [x] Public details and authorized create, edit, and delete still work. Browser auth, antiforgery, and field validation stay at the web boundary.

**Completion** Public details and authorized forms use IMovieService. The full Release suite passed, including Blazor authorization, antiforgery, form validation, and catalog behavior.

### CA-21 Route the Blazor grid through a scoped read operation

- [x] Move database access behind the service boundary while keeping one short-lived scope per grid request. Tests verify title search and stable ordering, and a browser verifies paging and sorting.

**Completion** The grid resolves IMovieService in a fresh async scope per request. All 108 Release tests passed, including title search and stable ordering. Headless Chrome verified year sorting and paging against a disposable SQL Server catalog.

### CA-22 Move controllers to Presentation

- [x] Discover all controllers from MovieApi.Presentation. Controller code has no persistence or mapper dependency. Keep the existing host, Swagger, authorization policies, and integration test entry point usable.

**Completion** The host loads controllers from the Presentation assembly, and integration tests target the executable Program. All 21 API discovery, Swagger, and authorization tests passed in Release.

### CA-23 Map application failures to Problem Details

- [x] Services return typed outcomes and controllers translate them to HTTP. Verify Problem Details and appropriate 400, 404 and 409 responses, and 406 for an unsupported requested response format. Preserve bearer 401/403 behavior.

**Completion** MVC renders validation and missing-resource responses as Problem Details. The cast endpoint maps its service result to 404 or 409 with a reason, and unsupported response formats return 406. The new negotiation test failed before the change. Release verification passed all 115 tests with local SQL Server access, including bearer authorization and concurrent cast assignment.

### CA-47 Verify and record the Phase 2 handoff

- [x] Run the Release verification script and record the tested commit and result. Generate DocFX and confirm the controller pages are discoverable after the move.
- [ ] Smoke-test movie, actor, and review routes and the Blazor details, grid, and editor form in a running host. Record live Entra authorization when a configured tenant and editor are available.

**Completion** The implementation at `ee0df56` passed all 115 Release tests with local SQL Server access, including API, Swagger, authorization, and Blazor integration coverage. DocFX built without warnings and generated the Presentation controller pages. The interactive walkthrough and live Entra check remain pending.

### CA-48 Review Phase 3 and reassess Phase 4

- [x] Confirm Phase 3 ticket order and acceptance criteria for pagination compatibility, `X-Pagination`, and upgrading a populated SQL Server database to multiple genres per movie.
- [x] Defer the detailed Phase 4 review until the genre model and its API contract are available.
- [x] Record Phase 3 approval and confirm the branch includes PR #28.

**Completion** Phase 3 was approved on the branch descended from `92fc894`, the PR #28 merge. Del 4 applies paging to all retained endpoints that return lists. Del 5 is extended with the teacher's approval to let each movie have multiple reusable genres. CA-47's interactive walkthrough and live Entra check retain their pending status.

### CA-24 Define pagination inputs and metadata

- [x] Define a query model bound with FromQuery and PagedResult<T>. Verify page=1, pageSize=10, cap 100, invalid nonpositive values and metadata field names.

**Completion** Unit tests cover defaults, the size cap, a wide offset, and page totals. HTTP tests verify binding, invalid input, and JSON metadata fields.

### CA-25 Page the movie list in SQL Server

- [x] Apply existing filters before counting and paging. Verify defaults, capped sizes, deterministic ordering, filtered totalItems and an empty page beyond the result set. CA-32 updates the genre predicate to match any assignment and rechecks counts and page boundaries.

**Completion** SQL Server tests cover filtered totals, title ties across page boundaries, empty and out-of-range pages, and the 100-item cap with a 101-row catalog.

### CA-26 Page the actor list in SQL Server

- [x] Apply the shared paging contract and stable ordering to actor lists. Verify data and metadata agree.

**Completion** SQL Server integration coverage verified identifier ordering, default size, the second page, and the total actor count.

### CA-27 Page reviews for a movie in SQL Server

- [x] Apply paging within one movie and preserve the distinction between an empty collection and a nonexistent movie.

**Completion** SQL Server integration coverage verified that totals are scoped to one movie and that an empty review list and a missing movie retain their distinct HTTP responses.

### CA-28 Apply list pagination to the retained sample endpoint

- [x] The WeatherForecast sample is also a top-level list. Use the same defaults and metadata and update its tests and HTTP examples. Related cast and review collections inside a movie detail response retain their shape.

**Completion** Forecast responses keep their five-day horizon and share the HTTP paging contract. Tests cover the default, partial last page, out-of-range page, and the existing 406 behavior.

### CA-29 Add Genre and MovieGenre and migrate existing assignments

- [x] Create Genre and MovieGenre with required foreign keys and enforce one link per movie and genre pair. Backfill one assignment per movie from its legacy genre, reusing a shared Genre row for equal names. Detect blank or unmappable legacy data before removing the old column. Verify fresh migration and populated upgrade, including shared genre reuse and preservation of movie data.

**Completion** The third SQL Server migration validates legacy values, trims recognized whitespace, and shares genre rows by case-insensitive name. Tests cover fresh install, populated upgrades, rollback and recovery after invalid data, and downgrade protection. The generated idempotent SQL applied twice to a disposable database. DocFX built the updated relationship diagram with zero warnings.

### CA-30 Seed a reusable set of genres

- [x] Ensure Documentary and the demo genres exist in both empty and populated development databases. Seed fresh demo movies with valid genre assignments. Repeat initialization to verify that neither genres nor links are duplicated and existing assignments are preserved.

**Completion** The migration supplies the five reference genres. Development startup restores missing reference genres under its seed lock and preserves existing movie assignments. SQL Server tests verified both concurrent and repeated startup.

### CA-31 Require existing genres on movie creation

- [x] Classroom API creation and authorized Blazor creation require at least one existing genre and accept multiple selections. Validate all names before saving and store each assignment once. Verify empty and unknown selections return 400 Problem Details through the API and field errors in Blazor. A rejected request creates no movie, link, or genre rows.

**Completion** Classroom HTTP and authorized Blazor test-host requests can create movies with multiple existing genres. Empty and unknown choices produce field errors, and rejected writes leave all catalog tables unchanged.

### CA-32 Replace genre assignments on edit and update genre reads

- [x] API edits and Blazor forms prefill or replace the full set of assignments. Verify an invalid replacement preserves the previous set. Return genre names as an array in movie summaries and details. Match the single-name genre filter against any assignment before counting and paging. Verify a movie with multiple matching query conditions appears once. Update the grid and details to show all genre names, define and test a deterministic grid sort for multiple genres, and update API examples and tests for the collection contract.

**Completion** HTTP and Blazor tests verified replacement, preservation on invalid writes, canonical arrays, filtered counts, and concurrent edit conflicts. Headless Chrome verified the grid sorts by the alphabetically first genre in both directions. The repository uses movie ID to break ties.

### CA-49 Add a repeatable pagination practice catalog

100 practice movies give the ten-row Blazor grid ten full pages. The separate API integration tests use 101 movies to exercise the size cap and a nonempty second capped page.

- [x] Provide an opt-in SQL script that seeds 100 identifiable test movies with distinct titles and a filtered subset of at least 11 movies. Re-running it preserves existing data and does not add duplicates.
- [x] Document the Blazor title search and requests for the default page, filtered second page, capped first page, and a page past the end.

**Completion** The original 101-row script passed the API smoke checks. The follow-up seeded exactly 100 practice movies into `MovieApiDev`, which already held five demo movies. A second run inserted zero rows. Headless Chrome verified the first and tenth pages of the filtered Blazor grid. A disposable SQL Server check verified that the script recognizes previously seeded titles without duplicating them.

### CA-50 Review and rebalance test files

- [x] Review all unit and integration test files once the Phase 3 implementation is complete. Group related behavior into 4–15 declared xUnit test methods per file, counting each theory as one method. Fixture and helper files are excluded.
- [x] Keep existing coverage and document the full Release result, including intentionally skipped tests, before Phase 4.

**Completion** The 17 files containing xUnit tests now hold 4–13 declared test methods each. All existing cases were retained, with additional dependency and rating-boundary coverage. The complete Release suite ran with CI warnings treated as errors: 163 passed, 0 failed, and 2 classroom bearer-authorization theories were intentionally skipped.

### CA-33 Enforce the ordinary review limit

Use a typed creation result across the existing review layers, then enforce the limit and verify both the HTTP boundary and concurrent requests.

- [x] The tenth review succeeds, the eleventh returns 409, and two concurrent requests cannot push a movie past the cap.

**Completion** The service supplies the ordinary limit of ten. A transaction-owned SQL Server lock for each movie keeps the count and insert together across concurrent requests. SQL Server integration tests verified that the tenth review returns 201, the eleventh returns 409 Problem Details, and competing requests leave exactly ten rows. The full Release suite passed 165 tests with two intentional classroom authorization skips.

### CA-34 Enforce the lower limit for older movies

- [x] Use the stored release year and an injectable clock. Verify a movie exactly 20 release years old uses the ordinary cap and one older than 20 permits at most five reviews. Existing reviews stay intact.

**Completion** Review creation applies the service's UTC-year policy to the stored release year under the existing per-movie review lock. The nine Release review integration cases passed, including both age boundaries and preservation of existing reviews.

### CA-35 Verify duplicate actor assignment rules

- [x] One actor has at most one link per movie even under concurrency. Retain the existing ability to fill a role on a legacy link with a null role.

**Completion** Seven Release integration cases passed. The forced insert race verified SQL Server kept exactly one cast link with the winning role, and the legacy link test verified its null role could be filled.

### CA-36 Reject negative budgets

- [x] Verify zero and positive budgets are accepted and negative budgets fail before persistence. Repeat the check through the final PATCH path.

**Completion** The service rejects a negative budget before staging updates. Seven PATCH integration cases passed, including zero, a positive budget, and a negative budget that left both the movie and its details unchanged.

### CA-37 Limit documentary cast size

- [x] Allow ten actors and reject an eleventh even under concurrent assignment. Adding Documentary to the assigned genres also validates existing cast size.

**Completion** Twenty-four focused Release integration cases passed. Contending assignments left ten links, and adding Documentary through PUT accepted ten and rejected eleven. Cast inserts advance the same version movie edits check, so a concurrent genre change cannot invalidate a cast decision at commit.

### CA-38 Limit documentary budgets

- [x] Allow a budget of 1,000,000 and reject higher budgets. Validate the rule when the genre collection or details change, including when a single request changes both.

**Completion** PUT and PATCH validate the final genre and budget together. The focused Release run passed 48 cases, including genre-only, budget-only, and combined updates at and above the limit.

### CA-39 Enforce unique movie titles

- [x] Use a database-backed unique rule and map duplicates to 409. Verify create, edit and PATCH, including concurrent writes. Detect legacy collisions explicitly during rollout.

**Completion** The SQL Server index prevents duplicate titles under a consistent collation. The migration rejects legacy collisions and oversized titles before changing the schema. POST, PUT, and PATCH returned 409 for existing and concurrently inserted duplicates. The full Release suite passed 189 cases with two existing classroom authorization skips. [ADR 01](../ADR/ADR-01-Unique-Movie-Titles.md) records the comparison and rollout checks.

### CA-40 Define the protected JSON Patch contract

- [x] Use the .NET 10 System.Text.Json JsonPatchDocument on an allowlisted request model. Accept application/json-patch+json. Confirm the editor policy protects the endpoint and document the allowed fields and operations.

**Completion** The endpoint accepts `application/json-patch+json` and applies allowlisted replacements with the .NET 10 library. Sixteen Release PATCH cases passed, including explicit null for content rating and rejection of requests lacking the expected audience, write scope, or editor role. The [manual regression checklist](../guides/manual-regression-tests.md#movie-patch) lists supported operations and fields.

### CA-41 Apply movie and details changes together

- [x] Patch a movie and its details in one API request and one atomic save. Validate the final state of the genre assignments and details together. Verify combined success, missing movie, validation errors and rollback when any operation fails.

**Completion** PATCH applies operations to a detached edit model, resolves the final genre assignments, and saves the movie and details through one unit of work. The focused Release run passed 31 cases, including a combined update, creation of missing details, a missing movie, and an invalid genre leaving both records unchanged. CA-36 and CA-38 add the budget rules to this path.

### CA-42 Verify PATCH failures and concurrency

- [x] Cover malformed documents, unsupported paths or operations, wrong media type, unauthorized access, and concurrent edit behavior. Verify Problem Details and that failed patches leave both records unchanged.

**Completion** The focused Release run passed 38 cases with two existing classroom authorization skips. Malformed or unsupported documents, wrong media type, and bearer failures returned Problem Details without changing either record. Forced PATCH and PUT races returned 409 to the losing PATCH and kept the winner's changes.

### CA-43 Verify service rules with unit tests

- [x] At least three unit tests exercise service behavior independently of ASP.NET Core and SQL Server. Cover the two review limits and at least one documentary or uniqueness rule, alongside integration tests for persistence races.

**Completion** Eight service unit cases cover the ordinary and older-movie review limits plus the cast limit for movies with Documentary among their assigned genres. SQL Server integration cases verify that existing reviews above the cap survive and that competing writes cannot bypass the limits. The full CI-mode Release suite passed 213 cases (31 unit and 182 integration) with two existing classroom authorization skips.

### CA-44 Write the exercise reflection and final review guide

**Owner** Repository owner. This ticket is reserved for the user's own writing.

- [ ] Explain how this differs from Exercise 3, the benefits and costs of layers, and how to apply the approach in a real project. Link manual tests and record the full verification result.

**Completion** Pending.

### CA-51 Streamline the root README and organize detailed documentation

The repository owner moved this documentation follow-up ahead of their CA-44 reflection.

- [x] Keep the root README focused on the project overview, essential setup, and links to detailed documentation.
- [x] Move the Practice pagination walkthrough to `docs/guides/`, preserving the commands and expected results. Record the reasoning behind `X-Pagination` in a numbered ADR and link it to the guide.
- [x] Move other feature details to decision records or guides as appropriate and verify the README links.

**Completion** The root README links to the [local development guide](../guides/local-development.md) and [pagination practice guide](../guides/pagination-practice.md). [ADR 03](../ADR/ADR-03-Pagination-Metadata.md) explains the header choice. Verified the README links, generated DocFX pages, and reciprocal pagination links. DocFX reported zero warnings and errors.

### CA-52 Explain the purpose of complex and edge-case tests

Review tests whose purpose or setup takes time to understand. Start with the actor-deleted-before-cast-insert test, then review similar concurrency, migration, and boundary tests.

- [x] For each selected test, identify the behavior it protects, the regression it would catch, and what the simpler success-path tests miss.
- [x] Explain unusual setup next to the relevant test code. Document shared techniques alongside the test helper that implements them.
- [x] Flag tests whose purpose duplicates existing coverage. Simplify their setup only where the same regression is still exercised, and verify any changed tests with the Release suite.

**Completion** The integration test files explain the save interceptor, legacy migration fixtures, pagination and business-rule boundaries, and overlap in the cast and review tests. The actor-deletion test uses the host's existing migration step and retains the independent context that forces the failure. The CI-mode Release suite passed 213 cases with two existing classroom authorization skips.

### CA-53 Add cast when creating a movie

Let a signed-in editor select existing actors and assign roles in the create form. Save the movie and its cast together.

- [x] An editor can create a movie with zero or more cast members and see the saved cast on its details page.
- [x] Invalid roles, duplicate or missing actors, and cast above the documentary limit leave the database unchanged.

**Completion** The Release suite passed 224 tests with two existing skips. Form tests verified saving the cast with the movie and rejecting invalid submissions without inserting either.

### CA-54 Edit cast on an existing movie

Give signed-in editors an Edit cast action on movie details. Reuse the create form's cast fields and preserve changes made by another editor.

- [x] Editors can add actors, change roles, and remove cast members, including clearing the entire cast.
- [x] The form rejects invalid cast, stale submissions, and unauthorized access without overwriting existing entries.

**Completion** The CI-mode Release suite passed 232 tests with two existing skips. Form tests verified cast changes, clearing, authorization, malformed input, and stale submissions after an API write. A headless Chrome fixture verified that adding and removing rows preserves entered values and submits sequential field names.

### CA-55 Create an actor from the cast editor

Let an editor create an actor while adding a movie or editing its cast. Save the actor profile independently and select it in a new draft cast row.

- [x] Both cast forms can create and select an actor without losing draft movie fields, roles, or existing selections.
- [x] The actor appears in the saved movie's cast after the editor enters a role and saves.
- [x] Invalid actor details, missing antiforgery tokens, and unauthorized requests create no actor.

**Completion** The CI-mode Release suite passed 238 tests with two existing skips. Authorization, antiforgery, and input validation tests verified that rejected requests create no actor. Headless Chrome verified both published cast forms, including preserving the draft and saving the newly created actor in the cast.

### CA-56 Refresh the architecture overview

Bring the [architecture overview](../architecture/overview.md) in line with the current solution. The page still describes controllers as part of the host and omits the service boundary from the cast request path.

- [x] Describe where controllers are hosted and how the host registers Presentation, Services, and Data. Trace a current cast update from the API controller through the service and persistence layers. Verify the description against the source.
- [x] Use the existing architecture diagrams for detail and the [project map](../../src/README.md) for the application folders. Verify that the overview's internal links resolve and that DocFX renders the page.

**Completion** Verified the registration and cast request path against the host, controller, service, and repository. The Release documentation build and DocFX generation passed with zero warnings and errors. The generated overview contains the updated request path and all three diagram links and the database context cross-reference resolve.

### CA-57 Make the test rationale discoverable

The [test rationale guide](../guides/test-rationale.md) explains the purpose of complex and edge-case tests. Make it easy to find from the contributor docs and the test folder.

- [x] Add the existing guide to the DocFX contributor sidebar and verify that it opens in the generated site.
- [x] Link to the existing guide from the [tests README](../../tests/README.md) and verify that the relative link resolves.

**Completion** DocFX built with zero warnings and errors. Verified that the generated contributor sidebar links to the rendered guide and that the relative link in the tests README resolves.

### CA-45 Explore periodic review-limit enforcement


**Completion** Pending.

### CA-46 Choose an elective course experiment

The [Exercise 5 requirements](../course-requirements.md) define the required architecture, paging, business rules, JSON Patch, error handling, and a minimum of three service unit tests. Part 11 leaves the choice of elective open. The project includes these additions.

- **Blazor catalog and editor workflows.** Visitors can search by title, sort and page through the catalog, and read movie details, cast, and reviews. Signed-in editors can create, edit, and delete movies. They can set the cast when creating a movie, update roles and remove cast members on existing movies, and register an actor from the cast form without losing their draft. See the [Blazor walkthrough](../guides/blazor-walkthrough.md) and CA-53 through CA-55.
- **Authentication and authorization.** Microsoft Entra ID supports editor sign-in for Blazor. The API's JSON Patch endpoint requires a bearer token with the expected write scope and editor role. See the [Entra configuration guide](../guides/blazor-entra.md).
- **Versioned API and Swagger UI.** The existing routes and v1 preserve their contracts. The v2 movie list includes pagination metadata in the response body, and v2 movie creation accepts a nested release object. Swagger UI exposes both OpenAPI documents in Development. See [ADR 05](../ADR/ADR-05-API-Versioning.md).
- **Catalog model.** A movie can belong to multiple genres through a join table. The exercise describes one genre per movie. The catalog also supports an optional content rating. See the [database diagram](../architecture/database-erd.md).
- **Automated verification and documentation.** The test suite extends beyond the required service unit tests with SQL Server integration tests that cover API contracts, migrations, competing writes, and Blazor forms. GitHub Actions builds pull requests and runs the test suite on labeled pull requests, on demand, and on a schedule. DocFX generates documentation for pull requests labeled `gen-docfx` and publishes it after pushes to `main`. See the [test rationale](../guides/test-rationale.md) and the [verification](../../.github/workflows/verify.yml) and [documentation](../../.github/workflows/docfx.yml) workflows.
- **Development practice.** Agent-assisted planning, implementation, and review supported the work through scoped tickets and verifiable commits.

**Completion** The elective work is documented above. The separate optional periodic review cleanup job was skipped under CA-45.

## Atomic commits and approvals

- Work in ticket order within each approved phase. Review each staged diff and keep every commit focused on a single ticket. When a ticket splits into separately buildable steps, use the same ticket ID on every commit and update the backlog with the evidence observed at that step.
- Add behavior-focused tests before changing a rule or boundary when practical. Keep existing API, SQL Server, and Blazor tests in place and use disposable databases for migration and write checks.
- Track all required exercise sections in the table. The PDF uses **Del 4** twice and revisits the service layer in **Del 8**. Both Del 4 sections are tracked separately and their service requirements are completed together. Del 11 and the Del 6 worker are approval-gated electives.
