# EALC - Educational AI Development Lifecycle

I asked Codex to help me learn where to log events in MovieApi. Before it wrote any code, I asked it to quiz me. That gave me a way to compare my reasoning with its advice.

**I use test-driven development (TDD) to verify the agent’s work and atomic commits to learn from it.** I’ll use one [logging change](logging-lessons.md) to show how. As we go, think about where you’d let the agent work independently and where you’d ask it to stop.

## Three ways to look at the same change

- **Software Development Life Cycle (SDLC).** How does an idea become working software? Follow the [illustrated stages of software development](https://www.geeksforgeeks.org/software-engineering/software-development-life-cycle-sdlc/) from planning through testing, release and maintenance.
- **[Agentic Development Lifecycle (ADLC)](https://www.agenticlifecycle.ai/).** When an agent does some of the work, which checks can a tool run and which decisions need a person? In MovieApi, tests checked the output and I approved the plan.
- **Educational AI Development Lifecycle (EALC).** I added a learning goal to the process. I want to predict the result, inspect the agent’s work and explain what I’d change. Seeing [Mentimeter’s ADLC](https://adlc.mentimeter.com/) gave me confidence in this approach.

## EALC in five minutes

**Minute 1 · Start at 1 and follow the arrows clockwise.** I started by asking where to log events. After trying the demo, I had a different question. How could I pick out one useful event in all that output?

```mermaid
block-beta
    columns 5
    goal("1 · Pick a<br/>learning goal") space explore("2 · Quiz and<br/>inspect code") space plan("3 · Create the<br/>ICE backlog")
    space:5
    feedback("8 · Give<br/>feedback") space core(("  EALC  ")) space approve("4 · Approve<br/>the plan")
    space:2 name["Educational AI<br/>Development<br/>Lifecycle"] space:2
    review("7 · Try<br/>the demo") space record("6 · Atomic<br/>commits") space build("5 · Verify<br/>with TDD")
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
    style name fill:transparent,stroke:transparent,font-weight:bold
```

**Green** marks my decisions. I set the goal, approve the plan, try the result and give feedback. **Blue** shows where Codex and I work together on the code and backlog. **Gold** shows the work I delegate to Codex, one approved ticket at a time.

I moved the checkpoint from the second ticket to the fourth. When I tried the demo, the terminal was too noisy. I asked Codex to create LOG-07 so I could see one filter event without scrolling through routine SQL.

**Minute 2 · Set a boundary.** Find LOG-01 in the [original backlog](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/docs/backlog/TODO-LOGGING.md#log-01-debug-pagination). I asked Codex to wait for my approval. Where would you put your checkpoint?

**Minute 3 · Verify with TDD.** A caller asks for 200 items. The API caps the page size at 100. What should the log show? I asked Codex to turn that prediction into a test before changing the controller.

- **Red.** The test expects one event with both numbers. It fails because the event is missing.
- **Green.** Codex adds the event. The test now confirms 200 requested and 100 effective.
- **Refactor.** Codex addresses an analyzer warning and reruns the test. I can check that the behavior still holds.

**Minute 4 · Learn from atomic commits.** I use the [LOG-01 Git exercise](agentic-ai-session-log.md#4-follow-one-ticket-through-git). Each commit answers one question. How did Codex capture the event? What changed? How can I verify it? I pause before each diff to predict what I’ll find.

**Minute 5 · Challenge the result.** I’ll show you the [feedback exchange](agentic-ai-session-log.md#5-turn-feedback-into-another-ticket). Why did I ask for another ticket after the tests passed?

## Which Markdown files guide the work?

Follow the arrows from the rules and template to the record of what actually happened. Blue boxes are Markdown files. The other boxes show decisions and actions.

```mermaid
flowchart TD
    Rules["AGENTS.md<br/>Working agreements"] --> Tickets
    Ice["ICE-BACKLOG.md<br/>Score and describe tasks"] --> Tickets
    Tickets["TODO-LOGGING.md<br/>Tickets and acceptance criteria"] --> Approval{"Do I<br/>approve?"}
    Approval -->|Revise| Tickets
    Approval -->|Approved| Tests["TDD for verification<br/>Red, green, refactor"]
    Tests --> Git["Atomic commits for learning<br/>One decision at a time"]
    Git --> Evidence["TODO-LOGGING.md<br/>Test results and commit IDs"]
    Evidence --> Demo["agentic-ai-demo.md<br/>Lifecycle and file map"]
    Guides["mermaid.md and docfx.md<br/>Draw and preview"] --> Demo
    Demo --> History["agentic-ai-session-log.md<br/>Decisions and feedback"]
    History --> Feedback["My feedback"]
    Feedback -->|New ticket| Tickets
    classDef file fill:#dbeafe,stroke:#2563eb,color:#172554
    class Rules,Ice,Tickets,Evidence,Demo,Guides,History file
    style Approval fill:#d1fae5,stroke:#047857,color:#064e3b
    style Feedback fill:#d1fae5,stroke:#047857,color:#064e3b
```

| Open this file | What to look for in this session |
| --- | --- |
| [AGENTS.md](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/AGENTS.md) | I asked Codex to change the branch policy. The [atomic commit rules](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/AGENTS.md#atomic-commits-for-backlog-work) explain why LOG-01 spans several small commits, each belonging to one ticket. |
| [ICE-BACKLOG.md](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/docs/templates/ICE-BACKLOG.md) | ICE multiplies **Impact × Confidence × Ease**. LOG-01 scored 9 × 10 × 9 = 810. The score helped order the work. I still chose when to begin. |
| [TODO-LOGGING.md at the first checkpoint](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/docs/backlog/TODO-LOGGING.md) | Compare the checklist with the completion notes. The same file holds the plan before implementation and the evidence afterwards. |
| [Testing rules](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/AGENTS.md#7-testing-and-quality) and [local-development.md](local-development.md) | With **test-driven development (TDD)**, first see a test fail for the expected reason. Make it pass, then improve the code while keeping the test green. LOG-01 shows how an analyzer warning prompted that last step. |
| [logging-lessons.md](logging-lessons.md) | My quiz answers and the corrections explain why the agent changed its advice after inspecting the code. |
| [mermaid.md](mermaid.md) and [docfx.md](docfx.md) | Write the diagrams in Markdown and preview the generated documentation. The [session log](agentic-ai-session-log.md) records the decisions someone else can replay. |

The GitHub links preserve the files available at the first checkpoint. To see how feedback changed the plan, compare that snapshot with LOG-07 in `docs/backlog/archive/TODO-LOGGING.md`.

## Planning documentation in step 3

Every ICE backlog includes a dedicated documentation ticket. Identify the reader, the behavior they need to understand, the pages to update and the implementation prerequisites. Score the ticket and schedule it before handoff. Cover each PR even if the developer will review it later.

For example, a teacher reviewing JWT authorization needs token setup, one allowed request and one denied request. Test the instructions at the review commit, check links and navigation, and record the DocFX result. Keep credentials out of the evidence.

## Preparing a manual checkpoint

Every manual checkpoint ticket must include steps the developer can follow without the chat history. Use the manual verification section of `docs/templates/ICE-BACKLOG.md` before handing over the ticket.

1. State the learning goal and ask for a prediction.
2. Give the exact setup commands, entry points and disposable data. Identify each test account without recording credentials.
3. Pair each numbered action with the expected result. Include a successful case and a denied or invalid case. For example, try editing a disposable movie with and without the required permission, then read the movie again to check what persisted.
4. Explain how to clean up, reset and repeat the exercise.
5. Ask the developer to compare predictions with observations and record one change or decision. Say which work must wait for approval.

Keep the checkpoint **In progress** until the developer reports the result and approves continuing. Automated verification can prepare the demo. The developer still makes the decision.

## How I review the complete change

In my [pull request walkthrough](agentic-ai-pull-request.md), I compare two PRs from this branch, check whether CI ran the tests and explain what I want a peer to review before merging.
