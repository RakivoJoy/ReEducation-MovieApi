# Backend housekeeping

Make the repository easy to assess and maintain without changing features, public contracts or migration history. Deliver the README with the documentation handover. The remaining tickets were completed on the same handover branch.

## Prioritization

ICE = impact × confidence × ease, each scored from 1 to 10. Review higher scores first within the scheduled scope. Later means deferred, Ready means available, Blocked means waiting for prerequisites, In progress means underway and Done means verified.

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| HK-00 | Preview the project for hiring managers | 10 | 10 | 9 | 900 | Done |
| HK-01 | Audit repository health and dependencies | 8 | 9 | 9 | 648 | Done |
| HK-02 | Synchronize the catalog SQL script | 9 | 10 | 8 | 720 | Done |
| HK-03 | Complete the DocFX service reference | 9 | 9 | 8 | 648 | Done |
| HK-04 | Review developer examples and repository assets | 6 | 9 | 8 | 432 | Done |
| HK-05 | Simplify selected validation code | 5 | 7 | 6 | 210 | Done |
| HK-06 | Document and verify each housekeeping delivery | 9 | 9 | 8 | 648 | Done |

## Backlog items

### HK-00 Preview the project for hiring managers

No dependencies. A visitor should understand the application and one engineering decision without leaving the [root README](../../../README.md).

**Acceptance criteria**

- [x] Show the product, stack and a compact visual of an actual request before setup.
- [x] Preview the linked architecture, role demo, design decisions and tests with concrete outcomes. Keep source and verification links close to the claims.
- [x] Preserve essential setup, check links and rendering, and verify any test results against a full Release run.

**Completion** Verified 14 local README links including the evidence anchor. Inspected local DocFX previews in Chrome at 1200 px light and 530 px dark. Shortened the diagram labels for narrow screens. GitHub rendering awaits publication. The Release run (`dotnet test MovieApi.slnx -c Release`) passed 31 unit and 272 integration tests with zero skips on the unchanged application at d174cd7.

### HK-01 Audit repository health and dependencies

**Acceptance criteria**

- [x] Run read-only formatting, analyzer and package checks. Record actionable findings, including version differences, deprecated packages and advisories.
- [x] Separate verified problems from preferences. Keep package upgrades and bulk formatting out of the audit.

**Completion** At 0e690eb the Release analyzer rebuild passed without warnings. `dotnet format MovieApi.slnx --verify-no-changes --no-restore` exited 2 with 8,419 line-ending, 54 whitespace and 4 charset diagnostics. Git stores the C# files as LF. Avoid a checkout-wide rewrite. The nested cast predicate in MovieCatalog combines ID, existing role and length checks. Cover the blank-role exception before simplifying it.

`dotnet package list` reported no known vulnerabilities including transitive packages. The deprecated list includes xunit 2.9.3 and its v2 components. Plan a separate test framework review. The outdated list includes major upgrades outside .NET 10. Review patch alignment separately for JsonPatch, MVC Testing and OpenAPI (10.0.15) versus EF Core and Blazor (10.0.16). No dependencies changed.

### HK-02 Synchronize the catalog SQL script

**Acceptance criteria**

- [x] Use the [local guide](../../guides/local-development.md) to regenerate the idempotent MovieDbContext script and compare it with the tracked SQL.
- [x] Verify EnforceUniqueMovieTitles and repeat generation. Update the stale-script warning with the result. Leave account migrations separate and do not apply SQL.

**Completion** Two Release `dotnet ef migrations script --idempotent` runs for MovieDbContext produced identical hashes. Preserved the tracked UTF-8 convention and removed the generator’s trailing blank line. Verified legacy title guards, IX_Movies_Title and migration history. No SQL applied.

### HK-03 Complete the DocFX service reference

**Acceptance criteria**

- [x] Include Services and Service.Contracts metadata. Exclude Identity migration types from the reference while retaining the migration sources.
- [x] Build DocFX and follow links from the cast walkthrough to IMovieService and MovieCatalog. Check the generated navigation and authoring guide.

**Completion** DocFX produced both service pages and linked them from the cast walkthrough with zero warnings. After moving stale generated files aside, neither migration namespace appeared in the API navigation, manifest or cross-reference map.

### HK-04 Review developer examples and repository assets

**Acceptance criteria**

- [x] Lead MovieApi.http with catalog examples, verify routes and expected responses, and keep private session values out of the file.
- [x] Check screenshot references, ignore rules and line endings. Preserve historical evidence and avoid unrelated rewrites.

**Completion** Checked routes against the controllers. The Release filter for ListPaginationTests, ReviewsApiTests and CatalogAuthorizationTests passed 27 cases. Only the archived handover references the historical image. Kept it unchanged. Git ignores generated API, site, obj and .env files. All 134 tracked C# files use LF in the index.

### HK-05 Simplify selected validation code

Depends on HK-01. Proceed only for a demonstrated readability problem.

**Acceptance criteria**

- [x] Check coverage of MovieCatalog cast validation, including existing unassigned roles, before extracting any predicate.
- [x] Keep validation order, messages, API behavior and persistence unchanged. Run focused tests and the full suite.

**Completion** All 20 BlazorCastFormTests passed before and after extracting IsValidCastEntry, including retaining a blank role and rejecting a cleared assignment. The full Release suite passed 31 unit and 273 integration cases. Only the predicate changed in the service.

### HK-06 Document and verify each housekeeping delivery

Apply before handoff of every subsequent PR, once its selected changes are ready. Developers need reproducible setup and reviewers need accurate evidence.

**Acceptance criteria**

- [x] Update affected examples in the root README, local development and DocFX guides, and tests README for each delivered change.
- [x] Record the tested commit, commands, Release results, relevant generated output, link checks and limitations for each PR. Archive after all scheduled work is resolved.

**Completion** Local verification at `9c80d25` on docs/backend-handover. `dotnet build MovieApi.slnx -c Release -p:GenerateDocumentationFile=true -p:NoWarn=1591` and `dotnet docfx docs/docfx.json` completed without warnings or errors. `dotnet test MovieApi.slnx -c Release --no-build` passed 31 unit and 273 integration tests with zero skips. Checked 1,443 generated local links and fragments after repairing eight namespace links. The HTTP examples were checked against source and tests. No browser, hosted CI or publishing checks were performed in this pass. Formatting and package follow-ups remain recorded under HK-01.
