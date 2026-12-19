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

After ID-03, confirm all three seeded accounts can sign in through Blazor. Pause for the developer to try the isolated demo before changing deployed authentication. Keep the switch reversible.

**Acceptance criteria**

- [ ] Review one red-to-green test and its commit. Predict results for all four visitors. Browse anonymously, then sign in and out through Blazor as testuser, testmoderator and the private Admin in separate sessions. Only the owner tests Admin.
- [ ] Verify User cannot edit movies, Moderator can edit but cannot delete, and Admin can do both on disposable movies. Check server enforcement as well as visible controls. Confirm sign-out removes access.
- [ ] In Swagger UI, compare anonymous GET /api/movies with PATCH /api/movies/{id} using no token or an expired token (401), User (403), Moderator and Admin (success). Read back changes. Verify movie DELETE fails for Moderator (403) and succeeds for Admin.
- [ ] Record predictions, observations, the difference between 401 and 403 and one feedback item without credentials or tokens. Revise the plan as needed and wait for explicit developer approval before switching away from Entra.
- [ ] Run the full solution suite. On an isolated deployment, verify both teacher accounts through browser and API, failed escalation, private Admin access and anonymous browsing without Entra credentials.
- [ ] Document setup, reset, teacher walkthrough and rollback without secrets. With deployment approval, select Identity, verify old Entra sessions and tokens no longer grant access and record developer feedback.

**Completion** — Pending.

### ID-05 Retire unused Entra integration

Optional after ID-04 and explicit retirement approval. Keep this separate from the sign-in migration.

**Acceptance criteria**

- [ ] Remove obsolete Entra wiring, configuration and dependencies. Keep direct JWT bearer support. Update guides and link the replacement ADR from earlier decisions.
- [ ] Build and run the complete suite and repeat the access matrix without Entra. Handle external app registration changes separately with owner approval.

**Completion** — Pending.
