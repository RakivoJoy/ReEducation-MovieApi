# MovieApi logging backlog

**Completed.** After LOG-04 the developer requested quieter output, then authorized the remaining tickets. See the [EALC walkthrough](../../guides/agentic-ai-demo.md).

Use the [logging lessons](../../guides/logging-lessons.md) to choose one observable event per level. Preserve HTTP contracts, persistence behavior and production logging thresholds. Use structured properties with synthetic test data. Exclude credentials, connection strings, request bodies and raw search terms.

## Prioritization

Score Impact (learning value), Confidence (evidence for the estimate) and Ease (simplicity and low risk) from 1 to 10. ICE = Impact × Confidence × Ease. Review higher scores first, subject to approval and the checkpoint.

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| LOG-01 | Debug pagination | 9 | 10 | 9 | 810 | Done |
| LOG-02 | Trace applied movie filters | 9 | 9 | 8 | 648 | Done |
| LOG-03 | Information on confirmed creation | 9 | 9 | 7 | 567 | Done |
| LOG-04 | Warning on cast conflicts | 8 | 9 | 7 | 504 | Done |
| LOG-05 | Error on unexpected request failure | 9 | 7 | 6 | 378 | Done |
| LOG-06 | Critical on aborted startup | 7 | 7 | 5 | 245 | Done |
| LOG-07 | Focus Development tracing on movie filters | 9 | 10 | 9 | 810 | Done |
| LOG-08 | Explain the agent workflow with Mermaid | 9 | 9 | 8 | 648 | Done |

## Delivery and verification

Work on one ticket at a time. Use only its ID in each Codex commit subject. Plan separate buildable commits for test support or dependencies, behavior with xUnit coverage, and final verification where needed. Split at three files or 50 changed lines. Review each staged diff and run relevant checks before committing. Keep work In progress until verified. Record results and commit references under Completion. Run the full solution suite before reporting completion.

## Developer checkpoint after LOG-04

The developer reported excessive output and requested narrower tracing before continuing. Other manual checks were not reported. To repeat the read check, start Development without a namespace override and request `GET /api/movies?genre=Drama&pageSize=200`. Expect a single repository Trace describing the active predicates and an effective page size of 100 in the response header.

With editor access, open `/movies/create` and create a movie with a unique title and a valid genre. Check for one Information event with its saved ID. Open `/movies/{id}/cast/edit` in two tabs. Save a change in the first, then submit the stale second tab. Expect one Warning for that ID and a conflict response. Verify that the first change remains after reloading.

## Backlog items

### LOG-01 Debug pagination

Compare the bound query and converted page in `MoviesController.GetMovies`. Both values are available without another database call.

**Acceptance criteria**

- [x] A request for 200 emits one Debug event with structured requested and effective sizes of 200 and 100. An omitted size gives 10 and 10.
- [x] Verify the event is filtered at Information and the response and pagination header remain unchanged.

**Completion** — 9e4d61f. Both Debug cases failed before implementation. All 15 read logging and pagination cases passed with warnings treated as errors.

### LOG-02 Trace applied movie filters

After LOG-01, instrument `MovieRepository.ListAsync` where query conditions are selected. Reuse the log capture support from LOG-01 where practical.

**Acceptance criteria**

- [x] At Trace, verify which genre, year and actor predicates were applied. A whitespace-only genre is reported as skipped. No raw filter text appears.
- [x] At Debug, the Trace event disappears while the pagination event remains. Verify results and ordering are unchanged.

**Completion** — f8b0ff0. The initial Trace cases failed before implementation. All 20 read logging and pagination cases passed, including individual filters and ordering.

### LOG-03 Information on confirmed creation

After LOG-02, log the movie ID in `MovieCatalog.CreateWithCastAsync` after successful persistence. Check whether Services needs a direct reference to Microsoft.Extensions.Logging.Abstractions before adding one.

**Acceptance criteria**

- [x] Successful creation with or without cast emits one Information event with the saved ID.
- [x] Invalid input and duplicate-title failures emit no creation event.

**Completion** — b45d524. Both creation cases failed before implementation. All 20 creation, title and write integration cases and 8 service rule cases passed.

### LOG-04 Warning on cast conflicts

Reuse LOG-03 service logging. Treat a rejected stale edit as worth investigating for this exercise. Reconsider severity if conflicts are routine.

**Acceptance criteria**

- [x] Verify one Warning with movie ID for each conflict path in `MovieCatalog.UpdateCastAsync`, covering both the version check and a persistence race.
- [x] Successful updates and missing movies emit no conflict warning. Existing outcomes are preserved.

**Completion** — 062441f. Both conflict cases failed before implementation. All 27 write logging and cast form cases passed. Full solution with warnings treated as errors: 31 unit and 244 integration tests passed, zero failures. Two existing bearer authorization tests were skipped for classroom API writes.

### LOG-05 Error on unexpected request failure

After the checkpoint, inspect ASP.NET Core diagnostics before adding logging. Existing host logging may satisfy this ticket with tests alone. Seek separate approval if exception handling architecture must change.

**Acceptance criteria**

- [x] Simulate a failing dependency in a test host. Identify the category and verify a single request-level Error with exception context, without duplicating it in each layer.
- [x] Verify a normal 404 produces no such Error. Preserve existing HTTP behavior.

**Completion** — f9eda8f. All 19 Release logging cases passed. In Development, Microsoft.AspNetCore.Diagnostics.DeveloperExceptionPageMiddleware recorded the original exception once for HTTP 500 and no Error for 404. No additional handler was needed.

### LOG-06 Critical on aborted startup

After the checkpoint, inspect startup diagnostics around `app.SeedData()` in Program.cs. This example applies only when Development seeding is enabled. Reuse existing diagnostics where sufficient.

**Acceptance criteria**

- [x] Simulate initialization failure in isolation without modifying a real database. Verify one Critical event identifying the failed step and verify startup still fails.
- [x] Successful and disabled seeding produce no such Critical event. No new health endpoint or production failure switch is introduced.

**Completion** — 1d1f1ff. Missing Critical reproduced with a simulated context failure. All nine startup and seeding cases passed after the fix. Release solution run with warnings treated as errors passed 31 unit and 250 integration tests. Two existing classroom authorization tests were skipped.

### LOG-07 Focus Development tracing on movie filters

The demo command enabled Trace across MovieApi. Keep one educational example in Development and suppress routine SQL command output.

**Acceptance criteria**

- [x] Verify that MovieRepository alone among the instrumented classes allows Trace and that SQL command warnings remain visible.
- [x] Remove the broad demo override and verify the existing filter event without changing production settings.

**Completion** — 28df237. The new test first failed with no Trace event. All nine Development and read logging cases then passed against SQL Server. Production settings were untouched.

### LOG-08 Explain the agent workflow with Mermaid

Finish after LOG-05 and LOG-06 so the walkthrough can use the completed work. Adapt Google's agent lifecycle ideas for peers learning to work with a coding agent.

**Acceptance criteria**

- [x] Show the short lifecycle and a concrete feedback loop in two Mermaid diagrams with plain-language explanations.
- [x] Link to the inspiration and repository evidence, distinguish human decisions from automated checks, and preview both diagrams in DocFX.

**Completion** — 683345f and 4c695ff. Reviewed the EALC cycle, file map and feedback sequence in rendered DocFX. Verified the linked instructions against the checkpoint revision. Release tests passed 281 cases with two existing skips.
