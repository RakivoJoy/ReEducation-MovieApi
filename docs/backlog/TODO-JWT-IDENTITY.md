# Movie API authentication and authorization

Learn to explain who authenticated a request and which permission allowed it. Start with JWT validation independently of account storage. Then add ASP.NET Core Identity for local logins. Use an isolated demo database for teacher access.

Keep Entra working during development. Select one authentication configuration at startup. Disable Entra in the local JWT exercise only, then switch the deployed application after both replacement sign-in paths pass. Keep the existing configuration for rollback until the switch is verified. Removing Entra code is optional.

## Proposed access matrix

Each signed-in account has one role. Assign the listed cumulative permissions explicitly as repeated `permission` claims. Policies check permissions. Anonymous access is a request state with no role.

| Visitor | Role | Allowed operations | Permission claims added to the previous row |
| --- | --- | --- | --- |
| Anonymous | None | Browse movies, actors and reviews | None |
| Teacher using testuser | User | Also submit reviews | `reviews.create` |
| Teacher using testmoderator | Moderator | Also remove reviews and create or edit movies, actors and cast | `reviews.delete`, `catalog.write` |
| Private administrator | Admin | Also delete movies | `movies.delete` |

## Prioritization

Score Impact (learning and access control), Confidence (evidence) and Ease (simplicity and low risk) from 1 to 10. ICE = Impact × Confidence × Ease. Dependencies and manual approval take precedence over score. Ready means available, Blocked means waiting on a prerequisite and Later means optional. Use In progress during work and Done only after verification.

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| JWT-01 | Approve the JWT access matrix | 10 | 10 | 9 | 900 | Done |
| JWT-02 | Validate development JWTs independently of Entra | 10 | 9 | 7 | 630 | Done |
| JWT-03 | Enforce permissions on API writes | 10 | 8 | 6 | 480 | Done |
| JWT-04 | Verify JWT access through Swagger UI | 8 | 9 | 7 | 504 | Done |
| ID-01 | Persist Identity accounts and role claims | 10 | 8 | 6 | 480 | Done |
| ID-02 | Provision teacher accounts and private Admin | 9 | 9 | 7 | 567 | Done |
| ID-03 | Connect Identity to browser and API sign-in | 10 | 7 | 4 | 280 | Done |
| ID-04 | Run the manual Blazor EALC checkpoint before disabling Entra | 10 | 8 | 6 | 480 | In progress |
| JWT-05 | Align OpenAPI response metadata with actual API results | 8 | 9 | 6 | 432 | Ready |
| ID-05 | Retire unused Entra integration | 5 | 8 | 6 | 240 | Later |

## Backlog items

### JWT-01 Approve the JWT access matrix

Follow the [EALC walkthrough](../guides/agentic-ai-demo.md). Before coding, quiz the developer on authentication versus authorization and inspect Program.cs, CatalogAuthorization, MoviesController and CatalogAuthorizationTests together.

**Acceptance criteria**

- [x] Predict how the existing Entra role and delegated scope affect PATCH and how the cookie policy protects the cast form. Identify writes currently lacking a policy.
- [x] Record developer approval or corrections to the matrix, including changes to previously public endpoints and course examples. For each implementation ticket, start with a failing xUnit test, review atomic diffs and record verification.

**Completion** — Developer approved the matrix and changes to classroom API examples. Reviewed the quiz against Program.cs and CatalogAuthorizationTests. PATCH needs both editor role and write scope (403 if scope is absent). Cast forms use the editor cookie and antiforgery. Movie POST, PUT and DELETE, actor writes, cast assignment and review writes currently allow anonymous callers.

### JWT-02 Validate development JWTs independently of Entra

After JWT-01, use [dotnet user-jwts](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn) for local API requests. This phase needs no account database or login endpoint.

**Acceptance criteria**

- [x] An explicit Development setting selects local validation. Verify local and Entra tokens cannot cross configurations. Missing trust settings fail closed. Keep existing Entra tests green.
- [x] Integration tests exercise real bearer validation on a protected route. Valid tokens authenticate. Missing, expired, wrong-audience, wrong-issuer and incorrectly signed tokens receive 401. Cookies alone cannot authorize API writes.
- [x] Document local token creation for each role with the matrix claims in a guide. Keep keys and token values out of Git and logs.

**Completion** — Verified signed practice tokens and Entra isolation in 12 tests. Confirmed the SDK signing key location and repeated scope format. See the [practice guide](../guides/local-jwt.md).

### JWT-03 Enforce permissions on API writes

After JWT-02, use named policies for the local JWT configuration. Preserve existing Entra behavior while the replacement is developed.

**Acceptance criteria**

- [x] Cover review POST and DELETE, movie POST, PUT, PATCH and DELETE, actor POST and PUT and cast assignment. Test all applicable versioned and legacy routes. Update affected fixtures and API examples.
- [x] Table-driven tests verify the matrix, public reads and unchanged data after denial. A valid token with only a Moderator role and no required permission gets 403. Admin passes every Moderator check.

**Completion** — Verified all 11 write routes, public read after denied deletion and legacy behavior. 26 tests passed, two legacy tests skipped.

### JWT-04 Verify JWT access through Swagger UI

After JWT-03, use the existing ASP.NET Core OpenAPI generator and Swagger UI to prepare the API exercise for the later Blazor checkpoint.

**Acceptance criteria**

- [x] Test both OpenAPI documents for bearer requirements on protected API operations and anonymous access on public reads.
- [x] Verify Swagger UI can send a development bearer token to PATCH and clear authorization. Keep tokens out of saved examples and persistent browser storage. Continue to Identity after verification.

**Completion** — Both document tests passed. In an isolated Edge session Swagger sent application/json-patch+json and received 403 with a User token, then 401 after clearing authorization.

### ID-01 Persist Identity accounts and role claims

After JWT-04 verification, use the existing SQL Server and EF Core stack for ID-01. Review the migration and record the storage decision in an ADR.

**Acceptance criteria**

- [x] Apply migrations to clean and populated test databases. Confirm existing catalog data survives and rollback is documented.
- [x] Seed roles and cumulative claims idempotently through Identity managers. Verify effective principals match the JWT matrix after two runs, including every Moderator permission on Admin.

**Completion** — Clean and populated SQL Server migration checks and repeated role seeding passed. See [ADR 06](../ADR/ADR-06-Identity-Storage.md).

### ID-02 Provision teacher accounts and private Admin

After ID-01, seed all three Identity accounts in the isolated SQL Server database before Blazor verification. Keep teacher and administrator provisioning independent.

**Acceptance criteria**

- [x] Create separate local files for ID-02 under the owner's private configuration directory outside the repository and web root. Use `teachers.json` for the two demo logins and `admin.json` for the owner alone. Restrict file access to the owner, generate distinct passwords and never overwrite existing credentials.
- [x] Run separate explicit seed commands using UserManager and fixed role assignments. Verify missing or invalid input stops the affected command. Confirm all three accounts can authenticate after restart without loading the files.
- [x] Never commit provisioning files. Verify Git, build and publish outputs, logs and test evidence exclude credentials. Document private setup, rotation and removal of the local files without including values.
- [x] Only an explicitly enabled isolated demo creates testuser and testmoderator. Read passwords from protected configuration. Verify hashed storage, successful logins and repeat setup without resets or duplicate assignments.
- [x] Provision a private database-backed Admin separately. Test that demo setup cannot create or modify Admin, bind to an existing privileged account or grant elevated roles through request fields. No shared Admin credentials or public role selection.

**Completion** — Verified owner-only files outside Git, build and publish outputs. Both seed commands succeeded twice in MovieApiAuthDemo. Four account tests passed including invalid credentials input and privilege conflicts. See [private setup](../guides/demo-accounts.md).

### ID-03 Connect Identity to browser and API sign-in

After ID-02, document and approve the JWT issuer and client flow before adding dependencies. Identity's built-in bearer tokens are opaque. Use a standard OAuth/OIDC issuer integrated with Identity for JWT access tokens.

**Acceptance criteria**

- [x] Verify browser sign-in and antiforgery-protected sign-out with Identity cookies. Check server-side cast permissions and matching Blazor controls for all four visitors. Disable the development editor shortcut in this configuration.
- [x] Obtain real API access tokens through the selected flow. Verify issuer, audience, lifetime, signature and effective permissions against the same tests as JWT-03. Reject ID tokens and development tokens.
- [x] Test failed login, lockout and role removal. Document when existing cookies and JWTs lose access and verify newly issued credentials reflect the change.

**Completion** — Verified the three seeded logins, PKCE and Swagger PATCH in Edge against disposable data. Two consecutive Release runs passed 310 tests with two existing skips. See [launch instructions and session lifetime](../guides/demo-accounts.md).

### ID-04 Run the manual Blazor EALC checkpoint before disabling Entra

**In progress.** The learning goal is to distinguish a browser session from an API token and explain how permissions affect each. Pause for developer feedback here. Entra remains available under the original profiles.

#### Manual verification steps

1. **Prepare.** From the repository root, run `git show 2dbbb5c -- tests/MovieApi.IntegrationTests/IdentityLoginTests.cs`. Predict what happens when the same logged-in browser requests an edit page and calls an API without a bearer token. Record your predictions for the four visitors before checking the results below.
2. **Start.** Run `dotnet run --project src/MovieApi --launch-profile identity-demo`. Use the local MovieApiAuthDemo database only. Accounts are already seeded on the owner's machine. For another installation, follow [private setup](../guides/demo-accounts.md). Open `%LOCALAPPDATA%\MovieApi\Provisioning` in Explorer. Teachers use the two logins in `teachers.json`. Only the owner opens `admin.json`. Never paste secrets into the ticket.
3. **Anonymous.** In a private window, visit [Movies](https://localhost:7062/movies). Expect a public list with **Sign in** and no **Add a movie**. Navigate directly to `/movies/create` and expect the login page. In [Swagger UI](https://localhost:7062/swagger/index.html), choose Movie API v1. Use **Try it out** and **Execute** on GET `/api/movies` for 200. Try the PATCH below with any positive ID without authorizing. Expect 401.
4. **Moderator.** Close all private windows, then open a fresh private session. Sign in as `testmoderator` in Movies. Choose **Add a movie** and create two unique disposable movies, for example `Checkpoint UI 01` and `Checkpoint API 01`, each with year 2020, Drama and 100 minutes. Record the two IDs from the detail URLs. Edit the first runtime to 101 and save. Expect the new runtime and **Edit cast**, with no delete link. Request `/movies/{id}/delete` directly for 403. In Swagger authorize as described below, PATCH the second movie to 102 (204), then DELETE it (403). GET the same movie and verify 102.
5. **User.** Log out of both clients as described below. Start a fresh session as `testuser`. Verify the catalog and details have no add, edit or delete controls. Direct requests to `/movies/{id}/edit` and `/movies/{id}/delete` must return 403. Authorize in Swagger and try changing the second runtime to 103. Expect 403 and a GET showing 102.
6. **Admin, owner only.** Log out of both clients and start a fresh session as `admin`. Verify both edit and delete controls. Authorize in Swagger and PATCH the second runtime to 104 (204). Confirm it via GET. DELETE that movie in Swagger (204) and verify GET returns 404. Delete the first movie through its Blazor confirmation form and verify it disappears.
7. **Finish.** Sign out of both clients, close private windows and stop the server with Ctrl+C. If interrupted, delete only your recorded disposable movies as Admin. Record predicted and actual results, one explanation for 401 versus 403 and one change you would make. Report any mismatch before approving further work. Keep deployment and Entra changes paused.

**Swagger procedure for each signed-in role**

- Sign in through Blazor first. Use Swagger in the same private session. Select **Authorize**, check **movie-api**, then **Authorize** and **Close**. Allow localhost pop-ups. Leave the client secret blank.
- Use PATCH `/api/movies/{id}` with the numeric ID, `application/json-patch+json` and the body below. Change the number for each test. Replace `{id}` with the ID of your second test movie. Check the resulting `duration` with GET `/api/movies/{id}`. Use DELETE on that same route only for the disposable API movie.

```json
[{"op":"replace","path":"/duration","value":102}]
```

- For each role, select **Authorize** then **Logout** in Swagger and **Sign out** in Movies. Revisit a protected page to verify the login challenge. Close all private windows between roles. An expired token gives 401 after five minutes. Reauthorize to continue.


**Acceptance criteria**

- [ ] Review one red-to-green test and its commit. Predict results for all four visitors. Browse anonymously, then sign in and out through Blazor as testuser, testmoderator and the private Admin in separate sessions. Only the owner tests Admin.
- [ ] Verify User cannot edit movies, Moderator can edit but cannot delete, and Admin can do both on disposable movies. Check server enforcement as well as visible controls. Confirm sign-out removes access.
- [ ] In Swagger UI, compare anonymous GET /api/movies with PATCH /api/movies/{id} using no token or an expired token (401), User (403), Moderator and Admin (success). Read back changes. Verify movie DELETE fails for Moderator (403) and succeeds for Admin.
- [ ] Record predictions, observations, the difference between 401 and 403 and one feedback item without credentials or tokens. Revise the plan as needed and wait for explicit developer approval before switching away from Entra.
- [ ] Run the full solution suite. On an isolated deployment, verify both teacher accounts through browser and API, failed escalation, private Admin access and anonymous browsing without Entra credentials.
- [ ] Document setup, reset, teacher walkthrough and rollback without secrets. With deployment approval, select Identity, verify old Entra sessions and tokens no longer grant access and record developer feedback.

**Completion** — Waiting for the developer's manual results and decision. The Development profile is local only. A deployment requires separate approval and a key management plan.

### JWT-05 Align OpenAPI response metadata with actual API results

During the manual checkpoint, Swagger UI marked an anonymous review POST as undocumented 401 and listed 200 beside a description of 201 Created. Correct the generated contract across both API versions before closing this backlog. Preserve runtime behavior. This work is independent of Entra retirement.

**Acceptance criteria**

- [ ] Start with a failing integration test for `POST /api/movies/{movieId}/reviews`. The generated document must describe 201 with a review body and Location header, omit the incorrect 200 and include 400, 404 and 409.
- [ ] Document 401 and 403 wherever the active authentication configuration enforces them. Verify anonymous review creation returns 401 in Identity mode and Swagger UI no longer labels it undocumented.
- [ ] Audit every operation in `/openapi/v1.json` and `/openapi/v2.json`, including legacy routes. Match status codes, descriptions, headers, media types and schemas to observed behavior. Keep empty responses free of example bodies.
- [ ] Extend OpenAPI integration tests across both documents, compare representative successful and rejected requests with Swagger UI and run the full solution suite.

**Completion** — Pending.

### ID-05 Retire unused Entra integration

Optional after ID-04 and explicit retirement approval. Keep this separate from the sign-in migration.

**Acceptance criteria**

- [ ] Remove obsolete Entra wiring, configuration and dependencies. Keep direct JWT bearer support. Update guides and link the replacement ADR from earlier decisions.
- [ ] Build and run the complete suite and repeat the access matrix without Entra. Handle external app registration changes separately with owner approval.

**Completion** — Pending.
