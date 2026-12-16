# EALC session log · 2026-12-16

Return to the [five-minute EALC walkthrough](agentic-ai-demo.md). This record follows the decisions, checks and changes behind the demo.

## 1. Set the goal and adjust the working agreement

The developer asked the agent to keep a running demo log. The agent inspected the working tree and repository rules, then created `docs/agentic-ai-demo` from the refreshed main branch. The developer wanted fewer branch changes for small tasks. The agent updated `AGENTS.md` so later work could stay on a long-lived branch.

**Point out the intervention.** A single correction changed how the agent would approach future tasks in this repository. The developer could review the new rule in Git.

## 2. Explore before committing to a solution

The developer asked for multiple-choice questions before implementation. That exchange exposed an assumption in the agent's own advice. It had suggested tracing query construction in `MovieCatalog.ListAsync`. Reading the method showed that it forwards the call to `MovieRepository.ListAsync`, where the query is built.

**Try it together.** Open both methods in VS Code. Ask someone to find the line that settles the question. This is a quick way to check a confident recommendation against the code.

## 3. Agree on scope and stopping points

The developer requested a backlog and explicitly held implementation for approval. The agent proposed six tickets with acceptance criteria and a pause after the second. The developer approved the plan, authorized atomic commits under the Codex identity and moved the pause to **after LOG-04**.

Two kinds of permission came up. The developer decided which work to undertake. Separately, the execution environment required permission for operations such as fetching Git history and restoring tools. A successful tool call alone says nothing about whether the developer approved the plan.

## 4. Follow one ticket through Git

LOG-01 asked the agent to show both the page size a caller requested and the size the API actually used. Run these read-only commands from the repository root.

```powershell
git show ecc6b8e
git show 9e4d61f -- tests/MovieApi.IntegrationTests/MovieReadLoggingTests.cs
git show 9e4d61f -- src/MovieApi.Presentation/Controllers/MoviesController.cs
git show 64d242a
```

The middle two commands show **the same atomic commit** from two angles. Read the test, hide the implementation and predict where the controller gets each number. Then reveal the controller diff.

1. **Prepare.** The first commit added a way for tests to capture events from the test host.
2. **Implement and test.** In the second commit, read `MovieReadLoggingTests.cs` first. The example requests 200 items and expects an effective size of 100. Then compare that expectation with the controller change.
3. **Record evidence.** The third commit updated the acceptance criteria and recorded the test result. Compare the claim with the preceding diff.

**Why three commits for one ticket?** TDD describes how we worked. Git records the buildable steps another person can review. We kept the test and its implementation together so a peer can check out that commit and run it.

During the session, the two new Debug cases failed before implementation. The first working version passed the tests but produced analyzer warnings. The agent switched to .NET's built-in `LoggerMessage` generator and reran the checks with warnings treated as errors. The commit shows the resulting code and tests. The earlier failed run is recorded in the session and backlog.

## 5. Turn feedback into another ticket

After four tickets, 275 tests had passed. When the developer ran the demo, the terminal was too noisy to follow. The tests had verified the individual events. They had never asked whether a person could pick out the useful one.

```mermaid
sequenceDiagram
    actor Dev as Developer
    participant Agent as Coding agent
    participant Tests as Test host
    Agent->>Dev: Four tickets pass their checks
    Dev->>Agent: Too much output. Show one example.
    Agent->>Tests: Request movies with a genre filter
    Tests-->>Agent: No trace with the default settings
    Note over Agent: Enable Trace for MovieRepository only
    Agent->>Tests: Repeat the same request
    Tests-->>Agent: One filter event, routine SQL quiet
    Agent-->>Dev: Show the change and how to repeat it
```

Why did the developer see too much while the test saw nothing? The earlier demo command enabled tracing across a whole namespace. The new test started with the checked-in defaults. LOG-07 replaced that command with a Development setting for one class.

**Inspect the evidence.** Run `git show 28df237` and compare `DevelopmentLoggingTests.cs` with `appsettings.Development.json`. The developer authorized the remaining tickets. Only the noisy output was reported from the manual checkpoint.

For an optional live check, run the following command and open `https://localhost:7062/api/movies?genre=Drama&pageSize=200`. Watch for one Trace message identifying the genre filter. Check the `X-Pagination` response header for the effective page size of 100.

```powershell
dotnet run --project src/MovieApi --launch-profile https
```

## 6. Let evidence decide whether to add code

| What we asked | What the agent found | What changed |
| --- | --- | --- |
| Does a failed request already produce one Error? | The Development host captured the exception once. An unmatched route stayed quiet. | Tests alone in `f9eda8f`. |
| Does failed development seeding explain why startup stopped? | The test reproduced an aborted startup with no Critical event. | A targeted log and tests in `1d1f1ff`. The original failure still stops startup. |

The full Release run passed 31 unit and 250 integration tests. Two existing authorization tests were skipped for classroom API writes. These results cover the automated checks. A peer can still review the diff and try the demo locally before accepting it.

## 7. Revise the walkthrough after review

The developer corrected the ADLC attribution, suggested Mentimeter as a second reference and asked for an illustrated explanation of SDLC. After approval, EALC-01 updated the introduction. EALC-02 separated this history from the short walkthrough so peers can choose when to inspect the evidence.

**Developer feedback.** The developer asked us to emphasize TDD for verification and atomic commits for learning. Minutes 3 and 4 now let a peer predict the event, then read the test and implementation separately.
