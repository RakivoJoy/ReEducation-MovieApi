# Agentic AI workflow in MovieApi

**Where would you let the agent work independently, and where would you want it to stop?** Use this question to open a short walkthrough with a few classmates. Follow one change from the first request to the point where the developer takes over.

The example is a logging change. You can follow the whole workflow without knowing the logging levels. The [technical discussion](logging-lessons.md) is available if someone wants to dig into the code.

## Five-minute walkthrough

| Time | Show on screen | Ask your peers |
| --- | --- | --- |
| 1 min | The branch policy in `AGENTS.md` and the decision in step 1 below | What should the agent remember next time? |
| 1 min | The acceptance criteria and checkpoint in `docs/backlog/TODO-LOGGING.md` | What would you change before approving this plan? |
| 2 min | The three commits below, starting with the test | What evidence would convince you the change works? |
| 1 min | The open checkpoint after LOG-04 | Would you continue, ask for a fix or change the plan? |

## Session log · 2026-12-16

### 1. Set the goal and adjust the working agreement

The developer asked the agent to keep a running demo log. The agent inspected the working tree and repository rules, then created `docs/agentic-ai-demo` from the refreshed main branch. The developer wanted fewer branch changes for small tasks. The agent updated `AGENTS.md` so later work could stay on a long-lived branch.

**Point out the intervention.** A single correction changed how the agent would approach future tasks in this repository. The developer could review the new rule in Git.

### 2. Explore before committing to a solution

The developer asked for multiple-choice questions before implementation. That exchange exposed an assumption in the agent's own advice. It had suggested tracing query construction in `MovieCatalog.ListAsync`. Reading the method showed that it forwards the call to `MovieRepository.ListAsync`, where the query is built.

**Try it together.** Open both methods in VS Code. Ask someone to find the line that settles the question. This is a quick way to check a confident recommendation against the code.

### 3. Agree on scope and stopping points

The developer requested a backlog and explicitly held implementation for approval. The agent proposed six tickets with acceptance criteria and a pause after the second. The developer approved the plan, authorized atomic commits under the Codex identity and moved the pause to **after LOG-04**.

Two kinds of permission came up. The developer decided which work to undertake. Separately, the execution environment required permission for operations such as fetching Git history and restoring tools. A successful tool call alone says nothing about whether the developer approved the plan.

### 4. Follow one ticket through Git

LOG-01 asked the agent to show both the page size a caller requested and the size the API actually used. Run these read-only commands from the repository root.

```powershell
git show --stat ecc6b8e
git show 9e4d61f
git show 64d242a
```

1. **Prepare.** The first commit added a way for tests to capture events from the test host.
2. **Implement and test.** In the second commit, read `MovieReadLoggingTests.cs` first. The example requests 200 items and expects an effective size of 100. Then compare that expectation with the controller change.
3. **Record evidence.** The third commit updated the acceptance criteria and recorded the test result. Compare the claim with the preceding diff.

During the session, the two new Debug cases failed before implementation. The first working version passed the tests but produced analyzer warnings. The agent switched to .NET's built-in `LoggerMessage` generator and reran the checks with warnings treated as errors. The commit shows the resulting code and tests. The earlier failed run is recorded in the session and backlog.

### 5. Review the result and hand control back

The agent completed four tickets in 11 commits. The full suite passed 31 unit tests and 244 integration tests. Two existing authorization tests were skipped because bearer authorization is disabled for these API writes.

**Current state — waiting for developer verification.** The developer still needs to compare the live output with the expected behavior and check a conflicting edit. The remaining two tickets are on hold. The developer can report a discrepancy, revise the plan or confirm that work should continue.

For an optional live check, run the following command and open `https://localhost:7062/api/movies?genre=Drama&pageSize=200`. Compare the server output with the 200 and 100 values in the test. The override lasts for this run.

```powershell
dotnet run --project src/MovieApi --launch-profile https -- --Logging:LogLevel:MovieApi=Trace
```

## Continue the session

For the next entry, record what the developer observed, how it affected the plan, what the agent did and how a peer can verify the result. Add a diagram when it helps explain a decision or handoff. Follow the [Mermaid guide](mermaid.md).

<!-- Append the next session entry above this section. Reserve space here for a Mermaid sequence diagram of the developer, agent and tools. -->
