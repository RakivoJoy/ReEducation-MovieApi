# Blazor learning backlog

Build a public movie catalog and secure editor workflow in the existing .NET 10 MovieAPI application. Use the existing SQL Server database and keep the work on `feature/blazor-ui`. The tutorial begins with static server rendering and adds Interactive Server to the catalog at the end. API clients keep their existing routes and need Entra bearer tokens for catalog writes once the authorization work is in place.

## Sources

The exercise PDF links to these Microsoft Learn guides.

- [Part 1](<https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/movie-database-app/part-1?view=aspnetcore-10.0>)
- [Part 2](<https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/movie-database-app/part-2?view=aspnetcore-10.0>)
- [Part 3](<https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/movie-database-app/part-3?view=aspnetcore-10.0>)
- [Part 4](<https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/movie-database-app/part-4?view=aspnetcore-10.0>)
- [Part 5](<https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/movie-database-app/part-5?view=aspnetcore-10.0>)
- [Part 6](<https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/movie-database-app/part-6?view=aspnetcore-10.0>)
- [Part 7](<https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/movie-database-app/part-7?view=aspnetcore-10.0>)
- [Part 8](<https://learn.microsoft.com/en-us/aspnet/core/blazor/tutorials/movie-database-app/part-8?view=aspnetcore-10.0>)
- [Blazor authentication and authorization](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/?view=aspnetcore-10.0)
- [Secure a Blazor Web App with OpenID Connect](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/blazor-web-app-with-oidc?view=aspnetcore-10.0)
- [Secure a Blazor Web App with Microsoft Entra ID](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/blazor-web-app-with-entra?view=aspnetcore-10.0)

## Prioritization

Use the [ICE template](../../templates/ICE-BACKLOG.md) to score impact, confidence, and ease from 1 to 10. ICE is their product. Work in table order so each commit introduces a small concept on top of the previous one. Ready means the item can start. Later means it is waiting its turn or a prerequisite. Mark an active item In progress and mark it Done only after verifying its acceptance criteria.

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| BLAZOR-01 | Render the first Razor page | 9 | 10 | 9 | 810 | Done |
| BLAZOR-02 | List movies from SQL Server | 10 | 9 | 8 | 720 | Done |
| BLAZOR-03 | Open a movie detail page | 9 | 9 | 7 | 567 | Done |
| BLAZOR-04 | Sign in with Microsoft Entra ID | 10 | 8 | 5 | 400 | In progress |
| BLAZOR-05 | Sign out securely | 7 | 9 | 6 | 378 | In progress |
| BLAZOR-06 | Map the editor role to a browser policy | 10 | 9 | 6 | 540 | Done |
| BLAZOR-07 | Protect movie API writes with bearer tokens | 10 | 8 | 5 | 400 | Done |
| BLAZOR-08 | Protect actor and cast API writes | 9 | 8 | 7 | 504 | Done |
| BLAZOR-09 | Protect review API writes | 9 | 8 | 7 | 504 | Done |
| BLAZOR-10 | Create a movie with a static form | 9 | 9 | 6 | 486 | Done |
| BLAZOR-11 | Edit an existing movie | 9 | 9 | 6 | 486 | Done |
| BLAZOR-12 | Confirm and delete a movie | 8 | 8 | 7 | 448 | Done |
| BLAZOR-13 | Show field-level validation feedback | 8 | 8 | 8 | 512 | Done |
| BLAZOR-14 | Search by title | 7 | 9 | 8 | 504 | Done |
| BLAZOR-15 | Add the content-rating column | 7 | 9 | 6 | 378 | Done |
| BLAZOR-16 | Expose content rating in the API | 7 | 9 | 6 | 378 | Done |
| BLAZOR-17 | Display content rating in the UI | 6 | 9 | 9 | 486 | Done |
| BLAZOR-18 | Set content rating on create | 6 | 9 | 8 | 432 | Done |
| BLAZOR-19 | Change or clear content rating on edit | 6 | 9 | 8 | 432 | Done |
| BLAZOR-20 | Sort the catalog interactively | 7 | 9 | 5 | 315 | Done |
| BLAZOR-21 | Page through interactive results | 7 | 8 | 6 | 336 | Done |
| BLAZOR-22 | Walk through and verify the completed app | 8 | 9 | 6 | 432 | In progress |

## Working agreements

- Review the staged diff and commit one ticket at a time. Include its ID in the commit message and its code, focused tests, documentation, and backlog update in the same commit.
- If a check is pending, record the evidence and blocker under Completion, keep the ticket In progress, and update it in a later verification commit with the same ID.
- Add a comment where each Razor directive, class or component lifecycle concept, form binding, render mode, or authorization boundary first appears. Explain when it runs and why it is there.
- Use Microsoft Identity Web and single-tenant Entra web and API registrations. Keep credentials outside the repository. Finish the three API authorization tickets before release.
- Run focused checks at each step and the full solution suite before reporting implementation complete.

## Backlog items

### BLAZOR-01 Render the first Razor page

**Prerequisites** —

**Tutorial** part 1

Trace `AddRazorComponents`, `MapRazorComponents`, the root component, and `@page`.

**Acceptance criteria**

- [x] Open `/movies` and see its heading rendered as HTML. Verify the development root and Swagger still open.

**Completion**

Both BlazorPageTests passed. The test host checked the rendered HTML and followed the development redirect to Swagger.

### BLAZOR-02 List movies from SQL Server

**Prerequisites** BLAZOR-01

**Tutorial** part 2, part 3

Compare a controller action and a component lifecycle hook consuming the same query.

**Acceptance criteria**

- [x] Verify the list shows title, year, genre, and runtime from the shared API query. An empty database shows an empty catalog message.

**Completion**

All 19 focused catalog and API integration tests passed against disposable SQL Server databases.

### BLAZOR-03 Open a movie detail page

**Prerequisites** BLAZOR-02

**Tutorial** part 3

Follow a route parameter from the URL to the shared detail query.

**Acceptance criteria**

- [x] Follow a movie link to `/movies/{id:int}` and inspect its synopsis, cast, and reviews. Verify a missing ID returns HTTP 404.

**Completion**

The full solution passed 57 tests, including detail HTML and the 404 response for a missing movie.

### BLAZOR-04 Sign in with Microsoft Entra ID

**Prerequisites** BLAZOR-01

**Tutorial** Security guides

Distinguish the OpenID Connect challenge, callback, and local cookie.

**Acceptance criteria**

- [x] Verify anonymous browsing works and the sign-in endpoint challenges with authorization code and PKCE.
- [ ] Sign in through the configured single tenant and return to `/movies` with a secure session cookie.

**Completion**

Five focused integration tests passed. A live round trip is pending until a development tenant and app registration are configured.

### BLAZOR-05 Sign out securely

**Prerequisites** BLAZOR-04

**Tutorial** Security guides

Trace the two sign-out handlers and the return to the public catalog.

**Acceptance criteria**

- [x] An authenticated POST without an antiforgery token fails.
- [ ] Submit the sign-out POST with a valid token and verify the app and Entra session are signed out.

**Completion**

The sign-in and missing-antiforgery tests passed. A live sign-out round trip is pending tenant setup.

### BLAZOR-06 Map the editor role to a browser policy

**Prerequisites** BLAZOR-04

**Tutorial** Security guides

Inspect how an Entra app role is mapped to a server-side authorization policy.

**Acceptance criteria**

- [x] Verify that an authenticated `Catalog.Editor` passes the server policy and that an anonymous user and signed-in viewer fail it.

**Completion**

All five sign-in, sign-out antiforgery, and browser policy tests passed.

### BLAZOR-07 Protect movie API writes with bearer tokens

**Prerequisites** BLAZOR-06

**Tutorial** Security guides

Compare a browser session cookie with an API bearer access token.

**Acceptance criteria**

- [x] Verify movie POST, PUT, and DELETE require both delegated `Catalog.Write` and `Catalog.Editor`. Missing or invalid tokens receive 401, insufficient permissions receive 403, and authorized editor requests succeed.

**Completion**

All 70 solution tests passed. The bearer handler was exercised with signed test tokens, including a wrong audience and missing role or scope. Live Entra access is tracked in BLAZOR-22.

### BLAZOR-08 Protect actor and cast API writes

**Prerequisites** BLAZOR-07

**Tutorial** Security guides

Trace how the same policy protects additional controller actions.

**Acceptance criteria**

- [x] Verify actor create and update and cast assignment apply the bearer policy. Confirm public reads still work.

**Completion**

All 26 focused actor, cast, error, and authorization tests passed.

### BLAZOR-09 Protect review API writes

**Prerequisites** BLAZOR-07

**Tutorial** Security guides

Inspect where authorization runs relative to controller logic.

**Acceptance criteria**

- [x] Verify review create and delete apply the bearer policy and review reads remain public. Check that the tests cover every existing catalog mutation.

**Completion**

All 24 focused tests passed. The anonymous-write test covers all eight catalog mutations, and anonymous reads remain covered by integration tests.

### BLAZOR-10 Create a movie with a static form

**Prerequisites** BLAZOR-03, BLAZOR-05, BLAZOR-06, BLAZOR-08, BLAZOR-09

**Tutorial** part 2, part 4, part 5

Trace form mapping, server validation, and navigation after a successful POST.

**Acceptance criteria**

- [x] Verify an editor creates a movie through a named `EditForm` using shared API creation logic. Invalid input and invalid or missing antiforgery tokens cannot persist a movie.

**Completion**

All 22 focused tests passed. The browser POST exercises the real cookie handler, form mapping, and antiforgery middleware against SQL Server.

### BLAZOR-11 Edit an existing movie

**Prerequisites** BLAZOR-10

**Tutorial** part 2, part 4

Compare initial database values with the values posted by the form.

**Acceptance criteria**

- [x] Verify the static edit form is prefilled and changes persist via shared update logic. A movie deleted before submission yields a missing-record response.

**Completion**

All 24 focused tests passed, including form prefilling, a successful update, and the 404 response when the movie disappeared before submission.

### BLAZOR-12 Confirm and delete a movie

**Prerequisites** BLAZOR-11

**Tutorial** part 2, part 4

Compare the safe confirmation request and the state-changing form post.

**Acceptance criteria**

- [x] Verify GET shows confirmation, Cancel returns to the catalog, and an authorized antiforgery-protected POST deletes the movie via shared delete logic.

**Completion**

All 26 focused tests passed. GET left the record intact and deletion required an editor POST with antiforgery.

### BLAZOR-13 Show field-level validation feedback

**Prerequisites** BLAZOR-11

**Tutorial** part 5

Trace a data annotation to the error shown beside its input.

**Acceptance criteria**

- [x] Verify create and edit retain submitted values and show inline errors under the existing title, genre, year, and runtime rules.

**Completion**

All 12 browser form tests passed, including field-level errors and retained form values on create and edit.

### BLAZOR-14 Search by title

**Prerequisites** BLAZOR-02

**Tutorial** part 6

Follow a GET form value from the URL to a database predicate.

**Acceptance criteria**

- [x] Verify `/movies?q=...` is bookmarkable and filters in SQL Server. Cover partial matches, whitespace-only input, and zero results.

**Completion**

All 11 focused tests passed. The catalog query covered partial matches, whitespace, and no results while existing API filters still worked.

### BLAZOR-15 Add the content-rating column

**Prerequisites** BLAZOR-12

**Tutorial** part 7

Compare the EF model, generated migration, snapshot, and SQL.

**Acceptance criteria**

- [x] Apply the nullable `ContentRating` migration to a populated local test database and verify the rows are preserved and start unrated. Regenerate the tracked idempotent SQL script.

**Completion**

All five database tests passed. An existing row survived the migration with its original values and a null content rating. Regenerated the idempotent SQL script.

### BLAZOR-16 Expose content rating in the API

**Prerequisites** BLAZOR-15

**Tutorial** part 7

Inspect how a JSON contract represents the difference between omission and null.

**Acceptance criteria**

- [x] Verify reads expose the optional rating and writes accept G, PG, PG-13, R, NC-17, or null. Omitting the field on update preserves it. Explicit null clears it.

**Completion**

All 31 focused tests passed. The API round trip covered persistence, omitted and explicit null PUT values, and rejection of invalid ratings.

### BLAZOR-17 Display content rating in the UI

**Prerequisites** BLAZOR-16

**Tutorial** part 7

Compare formatting the same data in a list and on a detail page.

**Acceptance criteria**

- [x] Verify the list and details show the stored rating or “Unrated”.

**Completion**

All eight catalog page tests passed, including display of a stored rating and the Unrated fallback.

### BLAZOR-18 Set content rating on create

**Prerequisites** BLAZOR-13, BLAZOR-17

**Tutorial** part 7

Trace the select input to its form model and movie creation.

**Acceptance criteria**

- [x] Verify the editor can select an allowed rating or leave a movie unrated. The persisted rating appears on its detail page.

**Completion**

All 14 form tests passed. Creating with PG-13 persisted the value, and the Unrated selection saved null.

### BLAZOR-19 Change or clear content rating on edit

**Prerequisites** BLAZOR-18

**Tutorial** part 7

Compare an initial selection, a changed value, and an explicitly cleared value.

**Acceptance criteria**

- [x] Verify edit preselects the current rating and persists either a replacement or a cleared rating.

**Completion**

All 16 form tests passed, including preselection, replacement, and clearing of the stored rating.

### BLAZOR-20 Sort the catalog interactively

**Prerequisites** BLAZOR-14, BLAZOR-17

**Tutorial** part 8

Compare the static page and the server-side interactive component and its event handling.

**Acceptance criteria**

- [x] Verify an Interactive Server QuickGrid sorts without a full reload, respects the current title search, and creates a short-lived EF Core context per query.

**Completion**

All eight catalog page tests passed. Headless Chrome verified ascending and descending year sorting while the URL search stayed active and the document did not reload.

### BLAZOR-21 Page through interactive results

**Prerequisites** BLAZOR-20

**Tutorial** part 8

Inspect the relationship between the grid, its pagination state, and the query.

**Acceptance criteria**

- [x] Verify QuickGrid pages through filtered, sorted results across multiple pages and that a new search starts on the first page.

**Completion**

Nine catalog tests passed. Headless Chrome verified the second page retained the active search and sort, and a new GET search returned to the first page. A follow-up loaded QuickGrid's generated stylesheet and verified the paginator arrows were visible.

### BLAZOR-22 Walk through and verify the completed app

**Prerequisites** BLAZOR-19, BLAZOR-21

**Tutorial** part 1, part 8, security guides

Follow a full request from `Program.cs` through routing, rendering, form submission, and authorization.

**Acceptance criteria**

- [x] Add the contributor walkthrough to the DocFX guide navigation and verify the generated page and API reference link.
- [x] Run the full solution suite and verify interactive search, sorting, and paging in a browser.
- [ ] Verify live browser sign-in, sign-out, editor role assignment, and API access with tokens issued by the configured Entra tenant.

**Completion**

The Release verification passed all 100 tests with zero build warnings. Headless Chrome verified sorting and paging with search active. DocFX built without warnings from the compiled assembly and XML documentation. Live Entra checks remain pending because the workspace has no tenant registrations configured.
