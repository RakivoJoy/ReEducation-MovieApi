# MovieApi logging backlog

**Backlog approved.** Pause for developer verification before LOG-05.

Use the [class discussion](../guides/logging-lessons.md) to choose one observable event per level. Preserve HTTP contracts, persistence behavior and default logging thresholds. Use structured properties with synthetic test data. Exclude credentials, connection strings, request bodies and raw search terms.

## Prioritization

Score Impact (learning value), Confidence (evidence for the estimate) and Ease (simplicity and low risk) from 1 to 10. ICE = Impact × Confidence × Ease. Review higher scores first, subject to approval and the checkpoint.

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| LOG-01 | Debug pagination | 9 | 10 | 9 | 810 | Done |
| LOG-02 | Trace applied movie filters | 9 | 9 | 8 | 648 | Done |
| LOG-03 | Information on confirmed creation | 9 | 9 | 7 | 567 | Done |
| LOG-04 | Warning on cast conflicts | 8 | 9 | 7 | 504 | Done |
| LOG-05 | Error on unexpected request failure | 9 | 7 | 6 | 378 | Blocked |
| LOG-06 | Critical on aborted startup | 7 | 7 | 5 | 245 | Blocked |

## Delivery and verification

Work on one ticket at a time. Use only its ID in each Codex commit subject. Plan separate buildable commits for test support or dependencies, behavior with xUnit coverage, and final verification where needed. Split at three files or 50 changed lines. Review each staged diff and run relevant checks before committing. Keep work In progress until verified. Record results and commit references under Completion. Run the full solution suite before reporting completion.

## Developer checkpoint after LOG-04

**Stop here and wait for the developer to confirm the observations before LOG-05.** Use Development with a local test database. Run the host from PowerShell with `dotnet run --project src/MovieApi`. In Swagger, repeat `GET /api/movies?genre=Drama&pageSize=200` after each restart. Compare only the two new application events.

| Minimum level for MovieApi | Expected console output |
| --- | --- |
| Information (default) | Neither event |
| Debug | Requested size 200 and effective size 100 |
| Trace | Same Debug event plus the applied genre filter |

Set `$env:Logging__LogLevel__MovieApi = 'Debug'` in the host terminal before restarting, then repeat with `'Trace'`. Check that the response stays successful and the paging header reports size 100. After the write checks below, stop the host and restore the previous variable value, or use `Remove-Item Env:Logging__LogLevel__MovieApi` if previously unset.

With editor access, open `/movies/create` and create a movie with a unique title and a valid genre. Check for one Information event with its saved ID. Open `/movies/{id}/cast/edit` in two tabs. Save a change in the first, then submit the stale second tab. Expect one Warning for that ID and a conflict response. Verify that the first change remains after reloading.

- [ ] Developer records observations or discrepancies here and confirms whether to continue.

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

- [ ] Simulate a failing dependency in a test host. Identify the category and verify a single request-level Error with exception context, without duplicating it in each layer.
- [ ] Verify a normal 404 produces no such Error. Preserve existing HTTP behavior.

**Completion** — Pending checkpoint.

### LOG-06 Critical on aborted startup

After the checkpoint, inspect startup diagnostics around `app.SeedData()` in Program.cs. This example applies only when Development seeding is enabled. Reuse existing diagnostics where sufficient.

**Acceptance criteria**

- [ ] Simulate initialization failure in isolation without modifying a real database. Verify one Critical event identifying the failed step and verify startup still fails.
- [ ] Successful and disabled seeding produce no such Critical event. No new health endpoint or production failure switch is introduced.

**Completion** — Pending checkpoint.
