# MovieAPI catalog refactor backlog

Make the movie catalog easier to change through small refactors that preserve observable behavior. Keep the work on `feature/blazor-ui`. The current ASP.NET Core project, SQL Server schema, routes, and authorization policies define the baseline. Clean Architecture has its own future scope.

## Prioritization

Use the [ICE backlog template](../../templates/ICE-BACKLOG.md). Score impact, confidence, and ease from 1 to 10. **ICE = Impact × Confidence × Ease.** Run the existing suite for a baseline after approval. Then add the missing behavior checks before moving code. Reuse the existing tests for API rating omission versus explicit `null`, concurrent deletion, and Blazor form validation.

| ID | Backlog item | Principle | Impact | Confidence | Ease | ICE | Status |
| --- | --- | --- | ---: | ---: | ---: | ---: | --- |
| REF-01 | Verify that viewers cannot submit movie edits | Behavior-based testing | 9 | 9 | 8 | 648 | Done |
| REF-02 | Verify grid ordering when movies share a title | Behavior-based testing | 8 | 9 | 8 | 576 | Done |
| REF-03 | Separate movie reads from writes | Single Responsibility | 9 | 9 | 7 | 567 | Done |
| REF-04 | Move grid data loading out of Razor markup | Single Responsibility | 8 | 8 | 6 | 384 | Done |
| REF-05 | Share movie validation limits | DRY | 6 | 9 | 8 | 432 | Done |

## Backlog items

### REF-01 Verify that viewers cannot submit movie edits

The existing Blazor coverage checks access to the create page and exercises successful editor submissions. Add a test at the HTTP entry point, where a viewer can send an edit request directly.

**Acceptance criteria**

- [x] A signed-in viewer’s direct POST to the edit URL returns `403`, and the saved movie stays unchanged.
- [x] The existing editor test still proves that an authorized edit persists.

**Completion**

The focused Blazor form suite passed. The viewer used a valid antiforgery token, received 403, and the saved movie fields stayed unchanged.

### REF-02 Verify grid ordering when movies share a title

Pin the grid’s existing order with duplicate titles near a page boundary. A *tie-breaker* is the secondary sort field that determines the order when the primary field is equal. The grid uses movie ID as its tie-breaker.

**Acceptance criteria**

- [x] With an active title search and more than ten matching movies, the initial page contains the expected movie IDs in title-then-ID order.
- [x] A matching movie beyond the first page and a movie outside the search are both absent from the initial results.

**Completion**

The catalog tests passed. Duplicate titles were ordered by movie ID with search active, and out-of-page and unmatched rows were absent.

### REF-03 Separate movie reads from writes

Apply the **Single Responsibility Principle** by giving movie queries one home. Extract the existing list, summary, and detail reads into a concrete `MovieQueries` class. Keep writes in `MovieCatalog`. This picks up the outstanding read extraction described in [SOLID-04](TODO-SOLID.md#solid-04-move-movie-read-projections-into-a-focused-query-class).

**Acceptance criteria**

- [x] Existing API filters still combine correctly and return summaries. Both detail routes return the same representation and a missing ID returns `404`.
- [x] Blazor still renders details and prefills editor forms. API creation still returns a working `Location` URL.

**Completion**

The API list and both editor prefill paths now use MovieQueries. Focused API and Blazor tests passed. Detail extraction is pending.

The movie API, catalog page, and editor form tests passed. Both detail routes use MovieQueries, alongside SQL Server summary reads. Catalog writes stay in MovieCatalog.

### REF-04 Move grid data loading out of Razor markup

After REF-02 and REF-03, move the EF Core filter, count, sort, and page query into `MovieQueries`. Keep the QuickGrid event callback and rendering state in the component. Each grid request continues to use its own short-lived database context.

**Acceptance criteria**

- [x] The catalog still shows the same filtered first page, stable order for duplicate titles, and empty-state messages.
- [x] In a browser, sorting and paging still work with a search active, and a new search starts on page one.

**Completion**

Catalog page tests passed. Headless Chrome verified ascending and descending year sorting, paging with the filter active, and search resetting the page.

### REF-05 Share movie validation limits

Apply **DRY**, or *Don’t Repeat Yourself*, to the validation values already repeated across movie create and update. Share constants for the field limits and content-rating choices while keeping the existing request types and validation attributes. Use the same rating choices in the dropdown.

**Acceptance criteria**

- [x] The API and Blazor accept and reject the same values and retain their existing field feedback.
- [x] The API still preserves a rating when the field is omitted and clears it when explicit `null` is sent.

**Completion**

The API and form tests passed with the shared title, genre, year, and runtime limits. Rating choices are pending.

The full solution suite passed all 102 tests. The API and forms share the same rating choices, and tests still verify omitted and explicit null API ratings.

## Commit and verification rules

- Start implementation after backlog approval. Implement one ticket at a time. Put the ticket ID, its changes, and its backlog update in the same atomic commit. Review the staged diff and run focused checks before starting the next ticket.
- Record evidence in each ticket’s **Completion** section. Check only verified criteria. If a check is pending, mark the ticket **In progress**.
- Run the full solution suite after the last ticket. If a test exposes an existing behavior defect, document it separately so the refactor stays reviewable on its own.
