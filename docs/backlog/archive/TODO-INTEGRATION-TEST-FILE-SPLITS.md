# Integration test file splits

Make existing integration tests easier to navigate while preserving their coverage. Work on `test/integration-test-file-splits`, based on `origin/main`. The four tickets can be implemented independently.

## Rationale

During the Swagger work, we split the roughly 300-line `ApiTests.cs` into OpenAPI documentation and HTTP response suites. The split followed the behaviors under test. The follow-up scan found three files over 300 lines and one near the threshold with two classes already in place.

Use roughly 300 lines as a prompt to review a file for distinct responsibilities. The [test guide](../../../tests/README.md) already recommends 4–15 declared tests per file, with each xUnit theory counted once. Line count helps spot suites where repeated setup or long scenarios still make the file hard to scan. Keep cohesive scenarios together and share setup where that avoids duplication.

## Prioritization

Score impact, confidence, and ease from 1 to 10. **ICE = Impact × Confidence × Ease**. See the [ICE backlog template](../../templates/ICE-BACKLOG.md).

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| ITF-01 | Split Blazor movie form tests | 10 | 9 | 6 | 540 | Done |
| ITF-03 | Split movie API read and write tests | 7 | 9 | 8 | 504 | Done |
| ITF-02 | Split movie PATCH tests | 8 | 9 | 6 | 432 | Done |
| ITF-04 | Separate actor and cast test files | 4 | 10 | 9 | 360 | Done |

For each ticket, compare the discovered cases before and after the move, accounting for renamed classes. Preserve theory rows, assertions, authentication, and database isolation. Run the affected tests with SQL Server and run `dotnet test MovieApi.slnx -c Release` before closing the backlog. The earlier full-suite run encountered SQL Server connection and cryptographic errors, so record the verification environment and any remaining blockers.

## Backlog items

### ITF-01 Split Blazor movie form tests

[`BlazorMovieFormTests.cs`](../../../tests/MovieApi.IntegrationTests/BlazorMovieFormTests.cs) had 669 lines and covered editor sessions, cast submissions, and movie forms.

- [x] Group editor sign-in and authorization, cast forms, and movie forms in focused suites. Share browser setup, antiforgery, and form helpers where multiple suites use them.
- [x] Verify the moved sign-in, cast, and movie form cases, including rejected requests and persistence.

**Completion**

Split into BlazorEditorSessionTests, BlazorCastFormTests, and BlazorMovieFormTests with shared BlazorFormTestClient setup. All 16 original test methods were preserved and passed in the full Release run.

### ITF-02 Split movie PATCH tests

[`MoviePatchApiTests.cs`](../../../tests/MovieApi.IntegrationTests/MoviePatchApiTests.cs) had 406 lines. Final-state validation and rollback cases form a cohesive group.

- [x] Move validation and unchanged-state assertions into a PATCH validation suite. Keep success, authorization, missing movie, and concurrent edit cases together.
- [x] Verify the moved cases still check both the HTTP result and persisted state wherever the original did.

**Completion**

Moved validation scenarios into MoviePatchValidationTests and shared request and Problem Details helpers through MoviePatchTestClient. All 12 original test methods were preserved and passed in the full Release run.

### ITF-03 Split movie API read and write tests

`MoviesApiTests.cs` had 344 lines and mixed querying with writes.

- [x] Move list, filter, and detail cases into a read suite. Place create, update, delete, field validation, and concurrent write cases in a write suite.
- [x] Verify both suites preserve route coverage and their existing response and persistence assertions.

**Completion**

Split into MovieReadApiTests and MovieWriteApiTests. All 13 original test methods were preserved and passed in the full Release run.

### ITF-04 Separate actor and cast test files

`ActorAndCastApiTests.cs` had 286 lines and already contained separate actor and cast classes. The surrounding test reorganization provided an opportunity to split it.

- [x] Move the existing classes into `ActorsApiTests.cs` and `CastApiTests.cs` and keep test names discoverable under the same classes.
- [x] Verify actor and cast cases still run with their existing fixtures and assertions. Keep the three actor tests together as a cohesive suite.

**Completion**

Moved ActorsApiTests and CastApiTests into separate files, preserving all eight methods. The full Release run against local SQL Server passed 31 unit tests and 225 integration tests. Two existing classroom-mode authorization tests were skipped. Discovery matched all 227 baseline integration cases.
