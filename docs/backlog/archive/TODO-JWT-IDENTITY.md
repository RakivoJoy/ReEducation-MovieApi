# Movie API authentication and authorization

**Approved.** The completed combined exercise is historical. The next sequence has three reviewable PRs and two new manual checkpoints. Keep the approved access matrix below throughout.

## Delivery and delayed review

| PR | Branch | Work in execution order | Review |
| --- | --- | --- | --- |
| 1 | `feature/jwt-authentication` | JWT-06 → JWT-05 → JWT-07 → JWT-08 | Teacher JWT demonstration |
| 2 | `feature/identity-authentication` | ID-05 → ID-08 → ID-07 → ID-06 → ID-09 → ID-10 → ID-11 | Identity cookies only |
| 3 | `refactor/authentication-simplification` | AUTH-01 through AUTH-07 | Automated regression comparison |

PR 45 merged the combined implementation into main during the JWT review. Keep PR 46 as a standalone teaching reference. PR 2 targets updated main and carries forward the OpenAPI corrections. PR 3 targets PR 2. Verify each diff, preserve history and never merge locally into main.

After plan approval, finish the engineering work without waiting for either manual replay. At each checkpoint publish the tested commit, record its full SHA and PR link in the PR description and tracking log, then continue. Keep manual tickets **In progress** until the developer reports results and approves closure. Only an actual JWT PR with inspectable source unlocks removal. No deployment, external registration changes or automatic merges.

### Replay either snapshot

From the repository root in PowerShell, substitute the recorded full SHA and use a unique sibling worktree for each review. Run one host at a time. No branch switching is required.

```powershell
git fetch origin
$sha = '<tested commit SHA>'
$review = "../MovieApi-review-$($sha.Substring(0,8))"
git worktree add --detach $review $sha
Set-Location $review
dotnet tool restore
dotnet test -c Release
```

| Checkpoint | PR link and tested SHA | Automated evidence | Developer observations and decision |
| --- | --- | --- | --- |
| JWT-08 | [PR 46](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/46) · [58d74d989fdd3cbb8e69ade85094c4169fe1a68b](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/58d74d989fdd3cbb8e69ade85094c4169fe1a68b) | 304 passed, 2 skipped | Approved. Checks 1–7 passed, 8–13 waived. |
| ID-11 | [PR 47](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/47) · [872e634cddc3a350095cd6f2ebb11b552bf2bbbe](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/872e634cddc3a350095cd6f2ebb11b552bf2bbbe) | 302 passed, Edge rehearsal | Approved. All manual checks verified. |

When finished, stop the host and return to the original repository. Keep the worktree for repeat checks. Use the profile and instructions in the selected commit. Preserve the recorded snapshot if later commits change the PR. Record feedback against the SHA actually reviewed.

## Approved access matrix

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
| EALC-03 | Require a dedicated documentation ticket in every backlog | 9 | 10 | 10 | 900 | Done |
| JWT-01 | Approve the JWT access matrix | 10 | 10 | 9 | 900 | Done |
| JWT-02 | Validate development JWTs independently of Entra | 10 | 9 | 7 | 630 | Done |
| JWT-03 | Enforce permissions on API writes | 10 | 8 | 6 | 480 | Done |
| JWT-04 | Verify JWT access through Swagger UI | 8 | 9 | 7 | 504 | Done |
| ID-01 | Persist Identity accounts and role claims | 10 | 8 | 6 | 480 | Done |
| ID-02 | Provision teacher accounts and private Admin | 9 | 9 | 7 | 567 | Done |
| ID-03 | Connect Identity to browser and API sign-in | 10 | 7 | 4 | 280 | Done |
| ID-04 | Review the combined Blazor and JWT demo | 10 | 8 | 6 | 480 | Done |
| JWT-05 | Align OpenAPI response metadata with actual API results | 8 | 9 | 6 | 432 | Done |
| JWT-06 | Prepare the JWT review branch | 10 | 10 | 8 | 800 | Done |
| JWT-07 | Document and publish the teacher JWT demonstration | 10 | 9 | 8 | 720 | Done |
| JWT-08 | Checkpoint 1 — Review JWT authorization | 9 | 9 | 8 | 648 | Done |
| ID-05 | Retire Entra and the development editor shortcut | 9 | 9 | 6 | 486 | Done |
| ID-08 | Protect cookie-authenticated writes against CSRF | 10 | 9 | 5 | 450 | Done |
| ID-07 | Use one Identity session for Blazor and the API | 10 | 9 | 6 | 540 | Done |
| ID-06 | Remove JWT and OpenIddict from the application | 10 | 8 | 5 | 400 | Done |
| ID-09 | Expose the signed-in user's permissions | 7 | 8 | 7 | 392 | Done |
| ID-10 | Document and publish the Identity-only change | 9 | 9 | 7 | 567 | Done |
| ID-11 | Checkpoint 2 — Review cookie authentication | 10 | 9 | 8 | 720 | Done |
| AUTH-01 | Centralize permission names | 8 | 9 | 8 | 576 | Done |
| AUTH-02 | Declare policies on write actions | 9 | 9 | 7 | 567 | Done |
| AUTH-03 | Simplify host registration | 7 | 9 | 8 | 504 | Done |
| AUTH-04 | Align Blazor permission checks | 7 | 9 | 8 | 504 | Done |
| AUTH-05 | Simplify authentication test setup | 6 | 9 | 8 | 432 | Done |
| AUTH-06 | Document the final authentication architecture | 7 | 9 | 8 | 504 | Done |
| AUTH-07 | Publish the behavior-preserving refactor | 8 | 9 | 8 | 576 | Done |
| AUTH-08 | Diagram both implementations for pre-merge review | 8 | 9 | 9 | 648 | Done |

## Backlog items

### AUTH-08 Diagram both implementations for pre-merge review

After JWT-07, ID-10 and AUTH-06, help teachers and reviewers trace how a write gets authorized. Keep the two tested snapshots unchanged.

**Acceptance criteria**

- [x] Link the JWT and Identity implementation and request diagrams in the two guides. Build DocFX and preview the rendered diagrams.
- [x] Explain which PRs to compare before merging. Leave JWT-08 and ID-11 open for developer decisions.

#### Pre-merge review order

1. **JWT-07 / JWT-08** — [Practice diagrams](../../guides/local-jwt.md). Use PR 46 as a teaching reference only. Review the pinned commit, since main already received the combined implementation through PR 45. Do not merge the teaching branch into main.
2. **ID-10 / ID-11** — [Session diagrams](../../guides/demo-accounts.md) and [ADR 07](../../ADR/ADR-07-Identity-Sessions.md). Inspect PR 47 against main. Verify the default session scheme, sign-out, permission checks, antiforgery order and reversible issuer migration. Confirm no private inputs appear in Files changed. Resolve unexpected responses before approving.
3. **AUTH-06 / AUTH-07** — Review PR 48 against PR 47. Compare the explicit controller policies with Blazor controls and direct requests. Inspect the route coverage test. For a spot check repeat the Moderator PATCH and denied DELETE on the refactor using a new disposable movie, then clean up as Admin. No third approval checkpoint is required.
4. Before merging either change, confirm the intended base and head, required reviews and current CI results. After PR 47 reaches main, ensure PR 48 targets main and inspect its diff again. If prior work reappears or checks fail, hold the merge and investigate. Record manual observations and approval separately for each checkpoint.

**Completion** — Release host and DocFX built without warnings. Edge rendered both implementation diagrams and both request sequences. Both manual decisions were pending at the time of this build.


### EALC-03 Require a dedicated documentation ticket in every backlog

Make documentation a planned deliverable with its own owner ticket before handoff.

**Acceptance criteria**

- [x] Align AGENTS.md, the EALC walkthrough and ICE template on mandatory documentation tickets.
- [x] Identify the audience, changed behavior, pages, verification and evidence. Check each PR has documentation coverage and build DocFX.

**Completion** — Added the rule to AGENTS.md, the ICE template and EALC. JWT-07, ID-10 and AUTH-06 cover the three reviews. Release built cleanly and DocFX completed with one warning.

### JWT-01 Approve the JWT access matrix

Follow the [EALC walkthrough](../../guides/agentic-ai-demo.md). Before coding, quiz the developer on authentication versus authorization and inspect Program.cs, CatalogAuthorization, MoviesController and CatalogAuthorizationTests together.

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

**Completion** — Verified signed practice tokens and Entra isolation in 12 tests. Confirmed the SDK signing key location and repeated scope format. See the [practice guide](../../guides/local-jwt.md).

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

**Completion** — Clean and populated SQL Server migration checks and repeated role seeding passed. See ADR 06 (combined snapshot).

### ID-02 Provision teacher accounts and private Admin

After ID-01, seed all three Identity accounts in the isolated SQL Server database before Blazor verification. Keep teacher and administrator provisioning independent.

**Acceptance criteria**

- [x] Create separate local files for ID-02 under the owner's private configuration directory outside the repository and web root. Use `teachers.json` for the two demo logins and `admin.json` for the owner alone. Restrict file access to the owner, generate distinct passwords and never overwrite existing credentials.
- [x] Run separate explicit seed commands using UserManager and fixed role assignments. Verify missing or invalid input stops the affected command. Confirm all three accounts can authenticate after restart without loading the files.
- [x] Never commit provisioning files. Verify Git, build and publish outputs, logs and test evidence exclude credentials. Document private setup, rotation and removal of the local files without including values.
- [x] Only an explicitly enabled isolated demo creates testuser and testmoderator. Read passwords from protected configuration. Verify hashed storage, successful logins and repeat setup without resets or duplicate assignments.
- [x] Provision a private database-backed Admin separately. Test that demo setup cannot create or modify Admin, bind to an existing privileged account or grant elevated roles through request fields. No shared Admin credentials or public role selection.

**Completion** — Verified owner-only files outside Git, build and publish outputs. Both seed commands succeeded twice in MovieApiAuthDemo. Four account tests passed including invalid credentials input and privilege conflicts. See private setup (available in the Identity snapshot).

### ID-03 Connect Identity to browser and API sign-in

After ID-02, document and approve the JWT issuer and client flow before adding dependencies. Identity's built-in bearer tokens are opaque. Use a standard OAuth/OIDC issuer integrated with Identity for JWT access tokens.

**Acceptance criteria**

- [x] Verify browser sign-in and antiforgery-protected sign-out with Identity cookies. Check server-side cast permissions and matching Blazor controls for all four visitors. Disable the development editor shortcut in this configuration.
- [x] Obtain real API access tokens through the selected flow. Verify issuer, audience, lifetime, signature and effective permissions against the same tests as JWT-03. Reject ID tokens and development tokens.
- [x] Test failed login, lockout and role removal. Document when existing cookies and JWTs lose access and verify newly issued credentials reflect the change.

**Completion** — Verified the three seeded logins, PKCE and Swagger PATCH in Edge against disposable data. Two consecutive Release runs passed 310 tests with two existing skips. See launch instructions and session lifetime (available in the Identity snapshot).

### ID-04 Review the combined Blazor and JWT demo

Historical review of the combined implementation at `82b21ae`. The developer confirmed completion. These steps describe that snapshot only.

#### Manual verification steps

1. **Prepare.** From the repository root, run `git show 2dbbb5c -- tests/MovieApi.IntegrationTests/IdentityLoginTests.cs`. Predict what happens when the same logged-in browser requests an edit page and calls an API without a bearer token. Record your predictions for the four visitors before checking the results below.
2. **Start.** Run `dotnet run --project src/MovieApi --launch-profile identity-demo`. Use the local MovieApiAuthDemo database only. Accounts are already seeded on the owner's machine. For another installation, follow private setup (available in the Identity snapshot). Open `%LOCALAPPDATA%\MovieApi\Provisioning` in Explorer. Teachers use the two logins in `teachers.json`. Only the owner opens `admin.json`. Never paste secrets into the ticket.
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

- [x] Record developer completion of the local walkthrough and capture feedback for the next plan.

**Initial prediction** — The developer expected an error, probably 401 and possibly 409. The review POST showed 401 without a JWT and exposed misleading Swagger documentation.

**Completion** — Developer confirmed the local checkpoint. The requested follow-up is one Identity session after preserving JWT for teachers. Deployment and external registration changes are outside this review. No deployment approval or production verification is implied.

### JWT-05 Align OpenAPI response metadata with actual API results

After preparing the JWT review branch, fix the regression found during the combined demo. Swagger UI marked an anonymous review POST as undocumented 401 and listed 200 beside a description of 201 Created. Correct the generated contract across both API versions before closing this backlog. Preserve runtime behavior. This work is independent of Entra retirement.

**Acceptance criteria**

- [x] Start with a failing integration test for `POST /api/movies/{movieId}/reviews`. The generated document must describe 201 with a review body and Location header, omit the incorrect 200 and include 400, 404 and 409.
- [x] Document 401 and 403 wherever the active authentication configuration enforces them. Verify anonymous review creation returns 401 in Practice mode and Swagger UI no longer labels it undocumented.
- [x] Audit every operation in `/openapi/v1.json` and `/openapi/v2.json`, including legacy routes. Match status codes, descriptions, headers, media types and schemas to observed behavior. Keep empty responses free of example bodies.
- [x] Extend OpenAPI integration tests across both documents, compare representative successful and rejected requests with Swagger UI and run the full solution suite.

**Completion** — Two OpenAPI versions verified. A live review POST returned 401 anonymously and 201 with Location when authorized. Release passed 304 tests with two existing skips.

### JWT-06 Prepare the JWT review branch

After plan approval, prepare PR 1 from the reviewed main baseline. Use the JWT implementation through 39f0dbe and port only the relevant later test and guide improvements.

**Acceptance criteria**

- [x] Compare the PR diff with its base. Include Practice JWT validation, permissions, Swagger and local JWT tests with Arrange–Act–Assert comments. Exclude Identity storage, accounts, OpenIddict and secrets.
- [x] Preserve feature/jwt-identity and its published history. Verify a clean build and JWT tests before the OpenAPI correction.

**Completion** — Based on 39f0dbe with the later AAA comments. Verified a clean Release build, reviewed the changed source files and passed 22 JWT tests. Combined branch retained.

### JWT-07 Document and publish the teacher JWT demonstration

After JWT-05, make the JWT implementation independently runnable and inspectable before any retirement work.

**Acceptance criteria**

- [x] Verify the practice guide from a clean checkout with an isolated catalog and locally generated credentials. Include a working movie creation example and no reusable secrets.
- [x] Run the Release suite. Open PR 1 and record the actual URL, base, full tested head SHA and immutable source link. Verify the teacher can inspect the code with existing repository access. Do not change visibility.
- [x] Keep the reviewed JWT commit reachable after subsequent changes. A local branch or draft description alone cannot unlock removal.

**Completion** — [PR 46](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/46) targets main. Verified public repository and tested source at 58d74d989fdd3cbb8e69ade85094c4169fe1a68b. Clean checkout passed 304 tests with two skips.

### JWT-08 Checkpoint 1 — Review JWT authorization

After JWT-07, compare authentication failures with missing permissions at the published JWT commit.

This is the second manual review overall, following the approved ID-04, and the first of the two planned replays.

#### JWT practice questions · 25–34

Answer before checking the guide. Give a reason and identify one line of code or HTTP observation that would confirm each answer. These are optional study prompts.

25. Which part of the Swagger request proves that **Authorize** actually attached a credential? How would you report it safely?
26. A token is correctly signed but issued for another API. Should MovieApi accept it? Which setting decides?
27. What happens when the issuer differs from `dotnet-user-jwts` but the audience matches?
28. What changes if the machine clock runs ahead and the token is close to expiry? Find the clock tolerance.
29. How does a `scope` claim become a permission that a policy can evaluate?
30. A valid token has `catalog.write` but no Moderator role. Can it update an existing movie?
31. How could a User create a review while being denied permission to edit the same movie?
32. Why might a PATCH to a nonexistent ID give different results for a User and a Moderator?
33. Swagger displays a documented success example below a failed request. Which panel tells you what actually happened?
34. How would you demonstrate that a successful PATCH persisted when its response has no body?

#### Replay preparation for 58d74d9

1. Keep this checklist open in the original checkout. Stop any previous host. Run the shared **Replay either snapshot** commands above with `$sha = '58d74d989fdd3cbb8e69ade85094c4169fe1a68b'`. If the worktree already exists, enter it and check `git rev-parse HEAD` instead of adding it again. Run the suite only once. The historical baseline is 304 passed and two skipped.
2. In that worktree open [the pinned token guide](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/58d74d9/docs/guides/local-jwt.md). Run its first PowerShell block in terminal A. Open terminal B in the same folder and use the host block from that guide. Confirm port 7062 and Practice mode. Use only MovieApiJwtReview.
3. For each account use `Set-Clipboard -Value $moderator` in A, substituting `$user` or `$admin` as needed. Paste the raw token in Swagger **Authorize**, confirm, close and run `Set-Clipboard -Value ''`. Use a private browser and avoid clipboard history or sync. Check for the Bearer header without copying its value. Use **Logout** before changing accounts.
4. For the expired Admin case, keep the first Admin token for 15 minutes after issuance. Try the same valid PATCH with that expired token, expect 401 and confirm the duration is unchanged. Generate fresh tokens for remaining writes. Record the **Server response** in the table, one surprise and your approve or hold decision. Keep tokens, curl output and secrets out of the notes.


| Request | Developer prediction | Manual observation |
| --- | --- | --- |
| GET existing movie anonymously | 200 | 200 |
| PATCH without a token | 403 | 401 |
| PATCH with an expired Admin token | 200 | Waived (expected 401) |
| PATCH as User | 403 | 403 |
| PATCH as Moderator | 200 | 204 |
| DELETE as Moderator | 403 | Waived (expected 403) |
| DELETE as Admin | 200 | Waived (expected 204) |
| GET after deletion | 404 | Waived (expected 404) |

#### Bonus predictions before replay

9. Admin token without `movies.delete` — 403.
10. User token edited to claim Admin without a new signature — 401.
11. No user database lookup per request. The developer suggested that something is stored or hashed.

Review point for question 11 — Practice mode stores a signing key in user secrets. The API verifies the presented token's signature, issuer, audience and lifetime without looking up a stored token hash.

**Acceptance criteria**

- [x] Record the tested SHA, PR link and automated evidence before continuing. Keep the human outcome pending until reported.
- [x] Record the developer's predictions, observed statuses and feedback separately from automated evidence.

#### Manual checkpoint verification

1. Predict the result of PATCH with no token, a User token and a Moderator token. Use the recorded PR 1 SHA in the replay commands above. From the new worktree run `dotnet test -c Release`.
2. In PowerShell set `$env:ConnectionStrings__MovieApi = 'Server=lpc:localhost;Database=MovieApiJwtReview;Integrated Security=True;TrustServerCertificate=True'`. Follow the [practice guide](../../guides/local-jwt.md) at that commit to generate tokens. Keep the token shell open and run the host in a second shell with the same connection setting, `$env:AuthMode = 'Practice'` and `dotnet run --project src/MovieApi --launch-profile https`.
3. Open [Swagger v1](https://localhost:7062/swagger/index.html). Expect GET `/api/movies` to return 200. Choose **Authorize** with the Moderator token. POST `/api/movies` using `{"title":"JWT checkpoint 01","year":2020,"genres":["Drama"],"duration":100}`. Expect 201. Save the new movie ID from Location.
4. Use **Logout** in Swagger between tokens. PATCH only that ID with `application/json-patch+json` and `[{"op":"replace","path":"/duration","value":102}]`. Expect 401 without a token or after expiry, 403 for User and 204 for Moderator. Confirm 102 with GET.
5. DELETE that movie as Moderator (403), then Admin (204). Confirm GET returns 404. Clear Swagger authorization, stop the host with Ctrl+C and close both shells. Record results without tokens. The developer reviews this SHA later and approves closing this checkpoint. The next PR can proceed once PR 1 exists.

**Completion** — Developer approved JWT-08 on 2026-12-20 with a partial manual replay.

- **Automated evidence.** The developer reran the pinned Release suite with 304 passed, 2 skipped and 0 failed.
- **Manual checks 1–7.** The developer reported all seven passed. Anonymous listing returned 200, Moderator creation returned 201, and anonymous GET showed duration 100. Rejected edits left it at 100. GET after the Moderator edit confirmed 102.
- **Waiver for checks 8–13.** The developer accepted the automated evidence and completed checks without waiting for expiry. Expired Admin PATCH, anonymous and User review creation, Moderator and Admin deletion, and GET after deletion were not manually verified. Cleanup of the practice movie is unconfirmed.
- **Learning feedback.** The developer noticed that copying a token again looked identical. Copying does not renew its expiry. We reviewed 401 versus 403 and why successful edits and deletions return 204 here. Keep the Identity review separate to reduce confusion between authentication mechanisms.

### ID-05 Retire Entra and the development editor shortcut

PR 2 only. After the JWT PR is open, bring forward the existing Identity store, role grants and separate provisioning commands. Keep the working combined implementation as a reference.

**Acceptance criteria**

- [x] Verify a populated demo database retains all three logins and role assignments. Use an isolated test database for migrations.
- [x] Remove Entra sign-in, external token trust, the bypass login, obsolete settings and direct Microsoft.Identity.Web dependency. Test that legacy sessions cannot grant access. Leave external registrations untouched.

**Completion** — Retired the classroom bypass and Entra dependencies. Verified legacy cookie rejection, both account migration cases and role provisioning. The combined implementation was already on main via PR 45.

### ID-08 Protect cookie-authenticated writes against CSRF

After ID-05, prepare antiforgery enforcement before accepting cookies on API writes.

**Acceptance criteria**

- [x] Provide a same-origin antiforgery token and document the request header. Verify missing or mismatched tokens cannot mutate data and valid submissions reach the intended handler.
- [x] Verify Swagger can supply the header after login without embedding credentials or weakening Blazor form protection. Keep public reads available.

**Completion** — Verified anonymous rejection and no-store tokens, missing and cross-session failures without deletion and successful authorized writes through Swagger with X-CSRF-TOKEN.

### ID-07 Use one Identity session for Blazor and the API

After ID-08, switch protected API operations to the same Identity session as Blazor. Preserve the permission matrix.

**Acceptance criteria**

- [x] Test cookie login once, then call Swagger without an OAuth dialog. Verify API 401 and 403 responses, browser login redirects and separate antiforgery errors.
- [x] Verify sign-out ends access in the same browser session. Test server enforcement for all four visitors on legacy and versioned routes.

**Completion** — Verified Swagger in Edge with all three accounts. Moderator and Admin PATCH returned 204 and User returned 403. Verified sign-out, legacy and versioned writes and PATCH Problem Details.

### ID-06 Remove JWT and OpenIddict from the application

Only after ID-07 and a verified PR 1 URL. Retire Practice and OAuth code paths on the Identity branch.

**Acceptance criteria**

- [x] Remove JWT handlers, token endpoints, OpenIddict registration, related direct packages and OAuth Swagger configuration. Test that bearer credentials alone grant no access.
- [x] Review a migration and rollback plan for obsolete issuer tables. Preserve account hashes, roles, claims and catalog data. Obtain approval before destructive database operations.
- [x] Replace obsolete runtime tests with cookie coverage. Retain the JWT tests and walkthrough at the published PR 1 SHA.

**Completion** — Retired all token endpoints and dependencies. Kept the documented review regression. Migration 20261219204957 transfers the four issuer tables to retired. Tested upgrade, rollback to 20261219191717_AddAuthorizationCodes and reapplication on a disposable database without losing the account, role or password.

### ID-09 Expose the signed-in user's permissions

After ID-06, document the proposed GET /api/me contract for a future browser client.

**Acceptance criteria**

- [x] Verify anonymous requests receive 401 and authenticated requests return only the username, roles and effective permissions. Exclude passwords, stamps, tokens and cookies.
- [x] Verify the server still rejects forbidden writes when a client ignores UI permissions. Do not introduce React or cross-origin settings.

**Completion** — Anonymous requests return 401. All three authenticated cases passed exact field and permission checks, alongside server-side enforcement tests.

### ID-10 Document and publish the Identity-only change

After ID-09, prepare PR 2 for comparison with the JWT implementation.

**Acceptance criteria**

- [x] Update OpenAPI, setup, rollback and teacher instructions. Record the replacement decision in an ADR linked to ADR 06. Verify fresh setup and upgrade without the provisioning files at runtime.
- [x] Run the full Release suite and DocFX. Record the actual PR URL, base, tested head SHA and verification evidence. Confirm the diff against PR 1 remains reviewable.

**Completion** — [PR 47](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/47) · [872e634cddc3a350095cd6f2ebb11b552bf2bbbe](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/872e634cddc3a350095cd6f2ebb11b552bf2bbbe) targets main after PR 45. Compared with PR 46 (56 files including Identity migrations). Verified setup and upgrade, 302 Release tests passed and DocFX built cleanly.

### ID-11 Checkpoint 2 — Review cookie authentication

After ID-10, demonstrate one login and independent server-side authorization and antiforgery checks.

This is the third manual review overall and the second replay. Use the same private browser session for Blazor and Swagger.

#### Identity practice questions · 35–44

Question 24 can wait. When ready, compare an already issued JWT with a fresh Identity request after the user's Moderator role membership is removed. Look for the security stamp validation interval and explain what happens to the claims.

These ten new questions are optional. Predict first, then identify the evidence you would trust.

35. If Movies is open in a regular window and Swagger in a private window, what will Swagger GET /api/me return after login in Movies?
36. What should the browser send on GET /api/me, and why can it work without JavaScript reading the session cookie?
37. How can you distinguish an API authentication challenge from a page redirect in the Network tab?
38. A signed-in User sends DELETE without a request token. Which check fails first and why?
39. After switching accounts, why should you fetch another request token even if the previous tab still displays one?
40. Why can you submit a Blazor form without manually entering a request token? Where do Blazor and Swagger each send it?
41. How could a stale page still display an edit button after logout? Which request would establish the current session state?
42. How would you verify that a failed PATCH never changed the SQL-backed movie using only HTTP requests?
43. If React runs on a different port, what assumptions about the browser origin and credential handling need revisiting?
44. Where would you check whether PR 48 changed the permission required for movie deletion, and which two role tests would reveal a regression?

#### Replay preparation for 872e634

1. Stop the JWT host and close its browser session. Start PowerShell at the original repository root. Use **Replay either snapshot** above with `$sha = '872e634cddc3a350095cd6f2ebb11b552bf2bbbe'`. For an existing worktree, enter it and confirm `git rev-parse HEAD`. Compare with the 302 passing tests at this snapshot.
2. Use only MovieApiAuthDemo. Existing seeded accounts can sign in directly. For a fresh database follow [private inputs and provisioning](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/872e634/docs/guides/demo-accounts.md) first. Stop if the configured database differs. Never paste passwords into the report.
3. Before each signed-in Swagger write, visit [GET /api/antiforgery](https://localhost:7062/api/antiforgery) in the same private session. In Swagger v1 select **Try it out**, enter the recorded movie ID and paste the plain text into **X-CSRF-TOKEN**. Choose `application/json-patch+json` for PATCH. Clear the clipboard. Fetch a fresh token after changing users.
4. For question 17 clear the header entirely. If Swagger prevents submission, enter `invalid` and record that variant separately. Expect HTTP 400 for a submitted invalid token. Verify the duration with a new GET before continuing. Record the actual codes, one improvement and an approve or hold decision. Keep session data private.


| Scenario | Developer prediction | Manual observation |
| --- | --- | --- |
| 12. Anonymous GET /api/me | 200 | 401. Anonymous catalog showed five movies. |
| 13. Swagger GET /api/me after testuser signs in through Blazor | 200 | 200. User with reviews.create. |
| 14. Does Swagger need a second login? | No | No. Swagger shared the browser session. |
| 15. Testuser opens /movies/create directly | 403 | Permission denied on direct navigation. The initial URL pointed to login. |
| 16. Moderator PATCH with valid request token | 200 | 204. Duration changed from 100 to 102. |
| 17. Moderator PATCH without request token | 401 | 400. A subsequent GET still showed 102. |
| 18. Moderator DELETE with valid request token | 403 | 403. The movie still existed. |
| 19. Admin DELETE with valid request token | 403 (disputed) | 204. Admin had movies.delete. GET then returned 404. |
| 20. Swagger GET /api/me after Blazor sign-out | 200 | 401. |

#### Bonus predictions before replay

21. The developer suggested preventing credential spoofing or exploitation of cached results.
22. A moderator submitting the hidden delete form with a valid antiforgery token receives 403.
23. React can use alternatives to JWT.

Review points — CSRF exploits the browser sending an existing session cookie with a forged request. A same-origin React client can reuse the Identity session and send the request token on writes. Server policies still enforce permissions.

**Acceptance criteria**

- [x] Record the PR 2 SHA, setup and test evidence. Rehearse the steps against the actual Swagger controls and update them before handoff.
- [x] Record the developer's observations and approval.

#### Manual checkpoint verification

Edge rehearsal on port 7184 confirmed Swagger PATCH 403 for User and 204 for Moderator and Admin. Only Admin could open the delete page. GET after cleanup returned 404.

1. Predict whether the same browser needs a second login for Swagger. Replay the PR 2 SHA. Follow demo setup (available in the Identity snapshot) for a disposable database. Run `dotnet run --project src/MovieApi --launch-profile identity-demo`. Use the owner's private teacher and admin inputs outside Git.
2. Open [Movies](https://localhost:7062/movies) and [Swagger](https://localhost:7062/swagger/index.html) in the same private session. Expect anonymous catalog reads to succeed and GET `/api/me` to return 401.
3. Sign in as testuser through Blazor. Execute GET `/api/me` without authorizing again. Expect User and reviews.create. Check that direct navigation to `/movies/create` returns 403. Sign out and confirm GET `/api/me` returns 401.
4. Sign in as testmoderator. Create a disposable movie through **Add a movie** with title Cookie checkpoint 01, year 2020, Drama and 100 minutes. Save its ID. In Swagger v1 use the antiforgery header from the setup guide. PATCH that ID with `[{"op":"replace","path":"/duration","value":102}]` (204). Repeat with an invalid header and value 103. Expect rejection and GET showing 102. Restore the header and verify DELETE returns 403.
5. Sign out. Only the owner signs in as admin. Refresh the antiforgery token, DELETE the recorded movie (204) and confirm GET returns 404. Sign out, close the private session and stop the server. Record predictions, observed results and one improvement without credentials. The developer approves checkpoint closure later. PR 3 preparation can continue.

**Completion** — The developer verified all checks and approved ID-11. The pinned Release run passed 31 unit and 271 integration tests. Moderator identity returned 200 and movie creation returned 201. Admin cleanup and logout succeeded. The demo host was stopped.

**Learning feedback** — The developer disputed the recorded Admin prediction and expected deletion to succeed. The observed 204 confirmed that expectation. Reading the duration after a rejected PATCH verified that the stored value stayed unchanged.

**Suggested improvement** — In the demo Swagger UI, fetch a fresh antiforgery request token for same-origin writes so users can switch accounts without copying tokens. Keep a manual option for practicing missing or invalid tokens.

### AUTH-01 Centralize permission names

Start PR 3 from the tested Identity snapshot.

**Acceptance criteria**

- [x] Use one set of permission constants for seeding and policy registration. Verify unchanged effective grants for every role.

**Completion** — Seeding and policy checks share the same claim and constants. All 35 focused tests passed.

### AUTH-02 Declare policies on write actions

After AUTH-01, replace controller-name and HTTP-method inference.

**Acceptance criteria**

- [x] Declare each permission explicitly. Add a test that detects unprotected catalog writes across API versions and verify public reads.

**Completion** — The route regression detected duplicate PATCH authorization before the change. All 12 focused checks passed with explicit action policies.

### AUTH-03 Simplify host registration

After AUTH-02, group related Identity and policy registrations in the existing host.

**Acceptance criteria**

- [x] Keep middleware order visible. Build and verify startup and authentication without new projects or dependencies.

**Completion** — 36 focused Release tests verified startup, login and API authorization. Middleware order remains in Program.

### AUTH-04 Align Blazor permission checks

After AUTH-03, use shared policies for page access and controls.

**Acceptance criteria**

- [x] Verify hidden links and direct requests agree for each role. Keep server-side checks on submitted forms.

**Completion** — 70 login, cast and Blazor tests passed before and after removing the old browser aliases. Pages and controls now use the same permission policies as API actions.

### AUTH-05 Simplify authentication test setup

After AUTH-04, review fixtures for repeated setup.

**Acceptance criteria**

- [x] Share setup only where it improves readability. Preserve isolated sessions, disposable databases, explicit AAA phases and the permission matrix.

**Completion** — Shared cookie handling for synthetic form and API clients. Real login fixtures retain independent sessions and databases. 92 focused tests passed.

### AUTH-06 Document the final authentication architecture

After AUTH-05, explain how browser sessions, CSRF and server policies interact.

**Acceptance criteria**

- [x] Update guides and diagrams, link both historical review commits and verify DocFX output. Keep future React hosting decisions open.

**Completion** — Linked both snapshots and documented the session and request token flow. DocFX built without warnings. Edge rendered the sequence diagram with 15 SVG text elements.

### AUTH-07 Publish the behavior-preserving refactor

After AUTH-06, compare the result with the PR 2 baseline. No third manual checkpoint.

Compared with 872e634, public route declarations were unchanged and normalized OpenAPI v1 and v2 matched (14 and 2 paths). Release passed 31 unit and 272 integration tests. Edge reproduced the ID-11 outcomes for all three accounts and confirmed cleanup with 404.

**Acceptance criteria**

- [x] Compare public routes, OpenAPI and authorization outcomes. Run the Release suite and record results, PR 3 URL and tested SHA.
- [x] Keep all merges subject to normal review. Close the backlog only after both manual reviews and all required checks are recorded.

**Completion** — [PR 48](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/48) targets feature/identity-authentication. [Tested commit 920b30f](https://github.com/RakivoJoy/ReEducation-MovieApi/tree/920b30f) followed only by tracking updates. No merges performed. Both manual reviews are now approved. PR review and merge decisions remain separate.
