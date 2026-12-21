# Movie API documentation handover

A hiring manager should see what the project does and where to find evidence in 30 seconds. A developer should be able to trace one request, explain a trade-off and run the example. A teacher should reach the role demo without reading contributor instructions.

Work on one documentation PR. Keep application behavior, migrations and historical submissions intact. Use the existing DocFX and Mermaid tooling. No new learning checkpoints.

## Prioritization

Score impact, confidence and ease from 1 to 10. ICE = impact × confidence × ease. Start with the reader journey, then follow dependencies. Ready means available, Blocked means waiting on a prerequisite. Use In progress during work and Done after verification.

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| DOC-01 | Give first-time readers a clear starting point | 10 | 10 | 9 | 900 | Done |
| DOC-02 | Separate current guides from course history | 8 | 9 | 8 | 576 | Done |
| DOC-03 | Make setup and write examples reproducible | 10 | 9 | 7 | 630 | Done |
| DOC-04 | Trace a catalog write through the backend | 10 | 9 | 7 | 630 | Done |
| DOC-05 | Show how Identity controls the same write | 9 | 9 | 7 | 567 | Done |
| DOC-06 | Verify the published reading paths before handoff | 10 | 9 | 6 | 540 | Done |

## Backlog items

### DOC-01 Give first-time readers a clear starting point

No dependencies. Read the current host, controller, tests and ADRs before describing capabilities.

**Acceptance criteria**

- [x] Keep the root README short. Open with the product, one engineering decision and links to its implementation and test. Preserve essential setup.
- [x] Give docs/index.md direct paths to the teacher demo, local setup, architecture and API reference. Make docs/README.md a contributor index covering ADRs 01–07. Remove placeholder prose.
- [x] Check that readers can reach the demo and a worked request from either landing page in at most two clicks. Record the paths.

**Verified** README and generated Home each link directly to Teacher quick check and the cast sequence (one click). Release and DocFX built without warnings.

### DOC-02 Separate current guides from course history

After DOC-01. Use docs/toc.yml and docs/guides/toc.yml to group guides by task. Move files only when it simplifies discovery.

**Acceptance criteria**

- [x] Put current Identity guidance first. Group historical JWT and Entra material separately from setup. Group EALC and authoring guides under contributor navigation.
- [x] Collect course requirements, original transcript, submission and phase artifact under docs/course/. Preserve original wording and attribution. Explain superseded statements in an English index. Repair inbound links, including archived links.
- [x] Inspect guides/image.png before deciding whether to keep it. Replace the stale CastAssignmentService example in guides/docfx.md with a verified type. Check links after moves.

**Verified** Checked moved links and archived paths. The original transcript and walkthrough are unchanged. Retained the unreferenced guides/image.png as historical evidence (256 passed, 33 skipped), outside the site.

### DOC-03 Make setup and write examples reproducible

No dependencies. Check launch profiles, provisioning code, controller policies and both EF contexts.

**Acceptance criteria**

- [x] Align local-development.md, teacher-demo.md, demo-accounts.md and ADR 06 links. Distinguish MovieApiDev from MovieApiAuthDemo and optional pagination data. Lead teachers to a read-only role check.
- [x] In manual-regression-tests.md explain permissions and the antiforgery header before the first write. Include expected responses, a read-back after rejection and owner-only cleanup. Keep credentials and tokens private.
- [x] Compare scripts/sql/movieapi-schema.sql with the current catalog migrations, including EnforceUniqueMovieTitles. Document how to generate a current script and the separate account migration path. Flag any stale tracked SQL for separate resolution. Do not apply database changes.

**Verified** Generated both idempotent scripts with Release --no-build. Confirmed EnforceUniqueMovieTitles and __AccountMigrationsHistory. No script applied. Checked profiles, provisioning, policies and status mappings against source. DocFX passed.

### DOC-04 Trace a catalog write through the backend

After DOC-01. Use the existing cast assignment example in docs/architecture/.

**Acceptance criteria**

- [x] Update overview.md and application-uml.md with a small dependency diagram. Show where the host wires services, where rules live and which layer handles SQL. Link to the actual classes.
- [x] Align cast-assignment-sequence.md with controller, service, repository and integration tests. Follow one successful request and one rejected request. Explain why the transaction matters in one sentence.
- [x] Check database-erd.md against EF mappings. Label it as the catalog model. Keep relevant keys and cardinalities readable. Split large diagrams by question.

**Verified** Compared project references, scoped registrations, cast code, CastApiTests and EF mappings. DocFX passed. Inspected the project map, UML, request race and catalog ERD at 520–540 px. Reordered relationships to remove crossings.

### DOC-05 Show how Identity controls the same write

After DOC-03 and DOC-04. Connect the architecture overview, demo-accounts.md and ADR 07.

**Acceptance criteria**

- [x] Reuse the existing Identity Mermaid diagrams. Give each diagram one home and link to it. Trace cookie validation, permission checks and antiforgery in actual execution order. Show where 401, 403 and 400 occur.
- [x] Show the role-to-permission relationship in a compact Identity ERD. Explain the two contexts sharing SQL Server and the cost of refreshing grants per request. Link to the role removal test.
- [x] Give every figure a question as its heading and a short takeaway. Prefer one concrete request over a framework glossary. Verify labels against source.

**Verified** Matched the three figures to IdentityExtensions, Program, AccountRoles, the auth snapshot and RoleRemovalChangesBrowserAndApiPermissions. Inspected dark rendering at 520 px. DocFX passed.

### DOC-06 Verify the published reading paths before handoff

After DOC-01 through DOC-05. Cover every independently delivered PR before handoff if the work splits.

**Acceptance criteria**

- [x] Follow the DocFX and Mermaid guides. Build the Release host and DocFX. Check changed links, fragments, cross-references, GitHub rendering and generated navigation. Record warnings and unresolved issues.
- [x] Inspect rendered diagrams at desktop and narrow widths. Check contrast, clipping, arrow direction, readable labels and dark mode where available. Record exactly which views were inspected.
- [x] Walk the hiring manager, teacher and developer routes from the landing pages. Remove repeated summaries and unsupported claims. Run the full Release tests and record the commit, commands and results. Distinguish local evidence from hosted CI.
- [x] Archive this backlog after verification and update links. Leave publication and merging to the owner.

**Local verification at `7371aef`**

- `dotnet build MovieApi.slnx -c Release -p:GenerateDocumentationFile=true -p:NoWarn=1591` and `dotnet docfx docs/docfx.json` completed with zero warnings and errors.
- `dotnet test MovieApi.slnx -c Release --no-build` passed 31 unit and 272 integration tests with zero skips. No application or migration changes.
- Checked 1,225 local HTML hrefs against generated files and fragment IDs, including the MoviesController reference. No missing targets. Checked relative Markdown paths, archived source snapshots and the moved course index. The screenshot path in the DocFX guide is a fenced example.
- Reviewed the README links to the repository and concurrency test, both landing pages to the teacher guide and cast race, and Home to Identity, architecture and the controller reference. Compared links with the existing GitHub README and public DocFX home. The new GitHub rendering, Coursework link on main, hosted CI and Pages deployment await publication. No live account exercise was repeated.
- Visually inspected local Chrome screenshots of all seven architecture figures at 1280 and 520–540 CSS pixels. Checked the project map and catalog ERD in desktop dark and narrow light, UML in light, and the cast sequence and three Identity figures in desktop light and narrow dark. Replaced overlapping ER diagrams and checked arrow direction, contrast and clipping. Reviewed Home and the teacher sidebar at 1220 px and Home at 540 px in dark mode. These were headless desktop browser views, not physical devices.

**Follow-up** Regenerate the tracked catalog SQL separately. Current script generation is documented in the [local guide](../../guides/local-development.md).
