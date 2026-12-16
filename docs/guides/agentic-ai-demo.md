# EALC - Educational AI Development Lifecycle

**Where would you let the agent work independently, and where would you want it to stop?** Use this question to open a short walkthrough with a few classmates. Follow one change from the first request to the point where the developer takes over.

The example is a logging change. You can follow the whole workflow without knowing the logging levels. The [technical discussion](logging-lessons.md) is available if someone wants to dig into the code.

## Three ways to look at the same change

- **Software Development Life Cycle (SDLC).** How does an idea become working software? Follow the [illustrated stages of software development](https://www.geeksforgeeks.org/software-engineering/software-development-life-cycle-sdlc/) from planning through testing, release and maintenance.
- **[Agentic Development Lifecycle (ADLC)](https://www.agenticlifecycle.ai/).** When an agent does some of the work, which checks can a tool run and which decisions need a person? In MovieApi, tests checked the output and the developer approved the plan.
- **Educational AI Development Lifecycle (EALC).** Our teaching adaptation adds a learning goal. Predict the result, inspect what the agent did and explain what you would change. Seeing [Mentimeter’s ADLC](https://adlc.mentimeter.com/) gave the developer confidence in this approach.

## EALC in five minutes

**Minute 1 · Start at 1 and follow the arrows clockwise.** We asked the agent to teach us how to choose logging locations. By the end of the first cycle, our question had changed to “How can we see one useful event in all that output?”

```mermaid
block-beta
    columns 5
    goal("1 · Pick a<br/>learning goal") space explore("2 · Quiz and<br/>inspect code") space plan("3 · Create the<br/>ICE backlog")
    space:5
    feedback("8 · Give<br/>feedback") space core(("EALC")) space approve("4 · Approve<br/>the plan")
    space:5
    review("7 · Try<br/>the demo") space record("6 · Commit<br/>and document") space build("5 · Test and<br/>implement")
    goal --> explore
    explore --> plan
    plan --> approve
    approve --> build
    build --> record
    record --> review
    review --> feedback
    feedback --> goal
    classDef human fill:#d1fae5,stroke:#047857,color:#064e3b
    classDef shared fill:#dbeafe,stroke:#2563eb,color:#172554
    classDef agent fill:#fef3c7,stroke:#b45309,color:#78350f
    class goal,approve,review,feedback human
    class explore,plan shared
    class build,record agent
    style core fill:#172554,stroke:#172554,color:#ffffff
```

**Developer (green)** sets the goal, approves scope, tries the result and gives feedback. **Developer and agent (blue)** explore the code and agree on tickets. **Agent (gold)** implements one approved ticket at a time, verifies it and records the evidence.

In this session, approval moved the review from two tickets to four. At that checkpoint, the developer reported excessive output. That feedback became LOG-07, a new ticket with a measurable goal for a movie-list request. Show one filter event and keep routine SQL quiet.

**Minute 2 · Set a boundary.** Find LOG-01 in the [original backlog](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/docs/backlog/TODO-LOGGING.md#log-01-debug-pagination). Which document tells the agent when to stop, and who can change that decision?

**Minutes 3–4 · Inspect the evidence.** Use the Git commands in step 4 of the session log. Read the test first. Predict what should happen when a client asks for 200 items.

**Minute 5 · Challenge the result.** Show the feedback exchange in step 5. Why did we need another ticket after the tests passed?

## Which Markdown files guide the work?

Follow the arrows from the rules and template to the record of what actually happened. Blue boxes are Markdown files. The other boxes show decisions and actions.

```mermaid
flowchart TD
    Rules["AGENTS.md<br/>Working agreements"] --> Tickets
    Ice["ICE-BACKLOG.md<br/>Score and describe tasks"] --> Tickets
    Tickets["TODO-LOGGING.md<br/>Tickets and acceptance criteria"] --> Approval{"Developer<br/>approval?"}
    Approval -->|Revise| Tickets
    Approval -->|Approved| Tests["TDD · Fail, pass, refactor"]
    Tests --> Git["Atomic commits<br/>One ticket per commit"]
    Git --> Evidence["TODO-LOGGING.md<br/>Test results and commit IDs"]
    Evidence --> Demo["agentic-ai-demo.md<br/>Session log and Mermaid diagrams"]
    Guides["mermaid.md and docfx.md<br/>Draw and preview"] --> Demo
    Demo --> Feedback["Developer feedback"]
    Feedback -->|New ticket| Tickets
    classDef file fill:#dbeafe,stroke:#2563eb,color:#172554
    class Rules,Ice,Tickets,Evidence,Demo,Guides file
    style Approval fill:#d1fae5,stroke:#047857,color:#064e3b
    style Feedback fill:#d1fae5,stroke:#047857,color:#064e3b
```

| Open this file | What to look for in this session |
| --- | --- |
| [AGENTS.md](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/AGENTS.md) | The developer changed the branch policy. The [atomic commit rules](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/AGENTS.md#atomic-commits-for-backlog-work) explain why LOG-01 spans several small commits, each belonging to one ticket. |
| [ICE-BACKLOG.md](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/docs/templates/ICE-BACKLOG.md) | ICE multiplies **Impact × Confidence × Ease**. LOG-01 scored 9 × 10 × 9 = 810. The score helped order the work. The developer still chose when to begin. |
| [TODO-LOGGING.md at the first checkpoint](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/docs/backlog/TODO-LOGGING.md) | Compare the checklist with the completion notes. The same file holds the plan before implementation and the evidence afterwards. |
| [Testing rules](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/AGENTS.md#7-testing-and-quality) and [local-development.md](local-development.md) | With **test-driven development (TDD)**, first see a test fail for the expected reason. Make it pass, then improve the code while keeping the test green. LOG-01 shows how an analyzer warning prompted that last step. |
| [logging-lessons.md](logging-lessons.md) | The quiz answers and corrections explain why the agent changed its advice after inspecting the code. |
| [mermaid.md](mermaid.md) and [docfx.md](docfx.md) | Write the diagrams in Markdown and preview the generated documentation. This page, [agentic-ai-demo.md](#session-log--2026-12-16), records the decisions someone else can replay. |

The GitHub links preserve the files available at the first checkpoint. To see how feedback changed the plan, compare that snapshot with LOG-07 in `docs/backlog/archive/TODO-LOGGING.md`.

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

### 5. Turn feedback into another ticket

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

### 6. Let evidence decide whether to add code

| What we asked | What the agent found | What changed |
| --- | --- | --- |
| Does a failed request already produce one Error? | The Development host captured the exception once. An unmatched route stayed quiet. | Tests alone in `f9eda8f`. |
| Does failed development seeding explain why startup stopped? | The test reproduced an aborted startup with no Critical event. | A targeted log and tests in `1d1f1ff`. The original failure still stops startup. |

The full Release run passed 31 unit and 250 integration tests. Two existing authorization tests were skipped for classroom API writes. These results cover the automated checks. A peer can still review the diff and try the demo locally before accepting it.

**Try this prompt on your own project**

> Inspect the current behavior first. Propose one small change and tell me how we can verify it. Wait for my approval. Then run the check, make the smallest useful change and show me the diff and test results. Stop for my review.

<!-- Continue with the next developer observation, decision and evidence. Follow the Mermaid guide for new diagrams. -->
