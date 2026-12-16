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

## Diagram space

Add each diagram here under the matching entry number. Start with the question it answers, then link to the code that supports it. Follow the [Mermaid guide](mermaid.md) for syntax and preview steps.

<!-- Append numbered session entries above Diagram space. Record the request, actions, decisions, checks and any open issues. -->
<!-- Add fenced mermaid blocks below as the class explores concrete examples. -->
