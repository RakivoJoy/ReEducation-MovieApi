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
| JWT-01 | Approve the JWT access matrix | 10 | 10 | 9 | 900 | Ready |
| JWT-02 | Validate development JWTs independently of Entra | 10 | 9 | 7 | 630 | Blocked |
| JWT-03 | Enforce permissions on API writes | 10 | 8 | 6 | 480 | Blocked |
| JWT-04 | Run the manual EALC checkpoint | 10 | 9 | 9 | 810 | Blocked |
| ID-01 | Persist Identity accounts and role claims | 10 | 8 | 6 | 480 | Blocked |
| ID-02 | Provision teacher accounts and private Admin | 9 | 9 | 7 | 567 | Blocked |
| ID-03 | Connect Identity to browser and API sign-in | 10 | 7 | 4 | 280 | Blocked |
| ID-04 | Verify teacher access and disable Entra | 10 | 8 | 6 | 480 | Blocked |
| ID-05 | Retire unused Entra integration | 5 | 8 | 6 | 240 | Later |

## Backlog items

### JWT-01 Approve the JWT access matrix

Follow the [EALC walkthrough](../guides/agentic-ai-demo.md). Before coding, quiz the developer on authentication versus authorization and inspect Program.cs, CatalogAuthorization, MoviesController and CatalogAuthorizationTests together.

**Acceptance criteria**

- [ ] Predict how the existing Entra role and delegated scope affect PATCH and how the cookie policy protects the cast form. Identify writes currently lacking a policy.
- [ ] Record developer approval or corrections to the matrix, including changes to previously public endpoints and course examples. For each implementation ticket, start with a failing xUnit test, review atomic diffs and record verification.

**Completion** — Pending.

### JWT-02 Validate development JWTs independently of Entra

After JWT-01, use [dotnet user-jwts](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/jwt-authn) for local API requests. This phase needs no account database or login endpoint.

**Acceptance criteria**

- [ ] An explicit Development setting selects local validation. Verify local and Entra tokens cannot cross configurations. Missing trust settings fail closed. Keep existing Entra tests green.
- [ ] Integration tests exercise real bearer validation on a protected route. Valid tokens authenticate. Missing, expired, wrong-audience, wrong-issuer and incorrectly signed tokens receive 401. Cookies alone cannot authorize API writes.
- [ ] Document local token creation for each role with the matrix claims in a guide. Keep keys and token values out of Git and logs.

**Completion** — Pending.

### JWT-03 Enforce permissions on API writes

After JWT-02, use named policies for the local JWT configuration. Preserve existing Entra behavior while the replacement is developed.

**Acceptance criteria**

- [ ] Cover review POST and DELETE, movie POST, PUT, PATCH and DELETE, actor POST and PUT and cast assignment. Test all applicable versioned and legacy routes. Update affected fixtures and API examples.
- [ ] Table-driven tests verify the matrix, public reads and unchanged data after denial. A valid token with only a Moderator role and no required permission gets 403. Admin passes every Moderator check.

**Completion** — Pending.

### JWT-04 Run the manual EALC checkpoint

After JWT-03, stop before Identity. The developer reviews one red-to-green test and the corresponding commit, then runs the following exercise against disposable data.

**Acceptance criteria**

- [ ] Predict results before sending requests. GET /api/movies anonymously. Repeat a valid PATCH /api/movies/{id} with no token, an expired token and each of the three valid tokens.
- [ ] Compare observations with a successful read, two 401 responses, User 403 and successful Moderator and Admin edits. Verify each edit by reading the movie. DELETE a disposable movie as Moderator (403), then Admin (success).
- [ ] Record predictions, observed statuses, explanation of 401 versus 403 and one feedback item without recording tokens. Revise the plan if needed. Wait for explicit developer approval before starting Identity.

**Completion** — Pending.

### ID-01 Persist Identity accounts and role claims

After JWT-04 approval, use the existing SQL Server and EF Core stack. Review the migration and record the storage decision in an ADR.

**Acceptance criteria**

- [ ] Apply migrations to clean and populated test databases. Confirm existing catalog data survives and rollback is documented.
- [ ] Seed roles and cumulative claims idempotently through Identity managers. Verify effective principals match the JWT matrix after two runs, including every Moderator permission on Admin.

**Completion** — Pending.

### ID-02 Provision teacher accounts and private Admin

After ID-01, separate repeatable demo setup from private administration.

**Acceptance criteria**

- [ ] Only an explicitly enabled isolated demo creates testuser and testmoderator. Read passwords from protected configuration. Verify hashed storage, successful logins and repeat setup without resets or duplicate assignments.
- [ ] Provision a private database-backed Admin separately. Test that demo setup cannot create or modify Admin, bind to an existing privileged account or grant elevated roles through request fields. No shared Admin credentials or public role selection.

**Completion** — Pending.

### ID-03 Connect Identity to browser and API sign-in

After ID-02, document and approve the JWT issuer and client flow before adding dependencies. Identity's built-in bearer tokens are opaque. Use a standard OAuth/OIDC issuer integrated with Identity for JWT access tokens.

**Acceptance criteria**

- [ ] Verify browser sign-in and antiforgery-protected sign-out with Identity cookies. Check server-side cast permissions and matching Blazor controls for all four visitors. Disable the development editor shortcut in this configuration.
- [ ] Obtain real API access tokens through the selected flow. Verify issuer, audience, lifetime, signature and effective permissions against the same tests as JWT-03. Reject ID tokens and development tokens.
- [ ] Test failed login, lockout and role removal. Document when existing cookies and JWTs lose access and verify newly issued credentials reflect the change.

**Completion** — Pending.

### ID-04 Verify teacher access and disable Entra

After ID-03, repeat the manual exercise with real sign-ins. Keep the switch reversible.

**Acceptance criteria**

- [ ] Run the full solution suite. On an isolated deployment, verify both teacher accounts through browser and API, failed escalation, private Admin access and anonymous browsing without Entra credentials.
- [ ] Document setup, reset, teacher walkthrough and rollback without secrets. With deployment approval, select Identity, verify old Entra sessions and tokens no longer grant access and record developer feedback.

**Completion** — Pending.

### ID-05 Retire unused Entra integration

Optional after ID-04 and explicit retirement approval. Keep this separate from the sign-in migration.

**Acceptance criteria**

- [ ] Remove obsolete Entra wiring, configuration and dependencies. Keep direct JWT bearer support. Update guides and link the replacement ADR from earlier decisions.
- [ ] Build and run the complete suite and repeat the access matrix without Entra. Handle external app registration changes separately with owner approval.

**Completion** — Pending.
