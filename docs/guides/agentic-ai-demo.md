# Agentic AI class demo

Follow the session from each request to the evidence that the work succeeded or still needs attention. As you read, ask which decisions came from the developer, which came from repository rules, and which the agent made.

## 01 · Start the session log · 2026-12-16

**Request.** Keep a running record of the demo and leave space for diagrams as we explore MovieApi.

| What the agent observed | What the agent did | Why it mattered |
|---|---|---|
| The working tree was clean on `test/logging-levels`. | Refreshed `origin/main` and created `docs/agentic-ai-demo`. | The class log can be reviewed separately from the logging tests. |
| The [DocFX guide](docfx.md) says the sidebar uses a table of contents. | Created this page and added it to the Guides sidebar. | Classmates can find the log without knowing its filename. |
| The sandbox blocked the Git fetch and NuGet access. | Requested permission for the affected commands and retried them after approval. | Both succeeded. The tool restore made the project's pinned DocFX version available. |

**Verification.** DocFX generated the page and its sidebar link. The build reported one unresolved reference to `MovieApi.Services.MovieCatalog` in the separate [Blazor walkthrough](blazor-walkthrough.md).

**Class discussion.** If the agent had stopped after saving the Markdown file, how would we know a classmate could find it on the documentation site?

## 02 · Plan a logging experiment · 2026-12-16

**Request.** Explore log levels and choose where to instrument MovieApi. Reuse long-lived branches for small changes.

**Actions.** Updated the branch policy in `AGENTS.md` on the existing branch. Inspected both host settings files, `MoviesController` and `MovieCatalog`. Both files set the default minimum to `Information` and the ASP.NET Core minimum to `Warning`.

**Experiment to try.** Predict which messages appear when a single movie list request emits all six levels. Repeat with a development override of `Trace` for `MovieApi.Controllers.MoviesController`. Compare the output, then discuss which messages belong in the application after the exercise.

**Pending.** The class will choose the logging location. No runtime logging changes or tests yet.

## 03 · Choose where to log · 2026-12-16

**Exercise.** For each level, choose the point where the code has enough evidence to describe the event accurately. Consider which callers the log should cover and whether another layer already records it.

| Level | Question for the class |
|---|---|
| Trace | Which code knows whether the genre filter was applied? |
| Debug | Where can we compare requested and capped page sizes? |
| Information | When can we confirm that a movie was saved? |
| Warning | Where can we detect a stale cast edit before saving? |
| Error | Where should we record an unexpected request failure once? |
| Critical | Where can we tell that a failure prevents startup? |

**Code review.** The earlier suggestion to trace query construction in `MovieCatalog.ListAsync` needs refinement. That method forwards the call. `MovieRepository.ListAsync` builds the query.

## 04 · Review the logging choices · 2026-12-16

We read the two answers to question 2 as a proposal to observe pagination at both ends of the call.

| Level | Class choice | What the code can tell us |
|---|---|---|
| Trace | A · Controller | The controller sees the supplied filters. The repository knows which conditions it applies. |
| Debug | A + C · Controller and repository | The controller can compare the requested and capped sizes. The repository receives only the capped value. |
| Information | C · Repository | Adding a movie stages it. The service can confirm creation after the save succeeds. |
| Warning | C · Data layer | A stale version can be detected in the service before EF Core attempts a save. |
| Error | E · Every layer | Logging the same exception repeatedly can inflate incident counts. Choose one place to log the failure. |
| Critical | D · Health checks | A running health endpoint cannot report a startup failure that prevented the host from listening. |

**Discussion.** Suppose a movie passes validation, then the database rejects the save. Which log entries would still be true?

## 05 · Plan the logging exercise · 2026-12-16

Saved the [lessons from the six answers](logging-lessons.md) and drafted the repository backlog in `docs/backlog/TODO-LOGGING.md`. Implementation awaits approval. After the first two tickets, the developer will compare the same request at three logging thresholds before the class moves on to writes and failures.

## 06 · Approve the plan and move the checkpoint

The developer approved the backlog and moved the pause to after LOG-04. The checkpoint now covers reading, creation and concurrent cast edits. The agent will keep each ticket's implementation and verification in separate commits.

## 07 · Verify the first four levels

Each new event started with a failing test. The tests captured structured fields so a change in console formatting would not break them. The .NET analyzers flagged the initial Debug call, so the implementation uses source-generated logging methods with `LoggerMessage`.

| Event | Evidence |
|---|---|
| Debug | Requested size 200 became 100. Omitting the size gave 10 for both fields. |
| Trace | Predicate flags identified applied filters without including the search text. |
| Information | Successful creation with and without cast produced the saved ID. Invalid genres and duplicate titles produced no creation event. |
| Warning | A stale version and a competing SQL write each produced one event. The Stage field distinguished the version check from the save. |

The full run passed 31 unit and 244 integration tests. Two existing bearer authorization tests were skipped for the classroom configuration. The developer checkpoint is open. Error and Critical remain pending.

## Diagram space

Add each diagram here under the matching entry number. Start with the question it answers, then link to the code that supports it. Follow the [Mermaid guide](mermaid.md) for syntax and preview steps.

<!-- Append numbered session entries above Diagram space. Record the request, actions, decisions, checks and any open issues. -->
<!-- Add fenced mermaid blocks below as the class explores concrete examples. -->
