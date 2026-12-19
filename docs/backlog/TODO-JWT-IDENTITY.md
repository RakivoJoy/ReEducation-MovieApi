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

## Backlog items

### JWT-01 Approve the JWT access matrix

Follow the [EALC walkthrough](../guides/agentic-ai-demo.md). Before coding, quiz the developer on authentication versus authorization and inspect Program.cs, CatalogAuthorization, MoviesController and CatalogAuthorizationTests together.

**Acceptance criteria**

- [ ] Predict how the existing Entra role and delegated scope affect PATCH and how the cookie policy protects the cast form. Identify writes currently lacking a policy.
- [ ] Record developer approval or corrections to the matrix, including changes to previously public endpoints and course examples. For each implementation ticket, start with a failing xUnit test, review atomic diffs and record verification.

**Completion** — Pending.
