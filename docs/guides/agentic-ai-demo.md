# EALC - Educational AI Development Lifecycle

**Where would you let the agent work independently, and where would you want it to stop?** Use this question to open a short walkthrough with a few classmates. Follow one change from the first request to the point where the developer takes over.

**Use test-driven development (TDD) to verify the agent’s work. Use atomic commits to learn from it.** A test lets you check a prediction. A small, focused commit lets you study one decision at a time. Our example is a [logging change](logging-lessons.md).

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
```

**Developer (green)** sets the goal, approves scope, tries the result and gives feedback. **Developer and agent (blue)** explore the code and agree on tickets. **Agent (gold)** implements one approved ticket at a time, verifies it and records the evidence.

In this session, approval moved the review from two tickets to four. At that checkpoint, the developer reported excessive output. That feedback became LOG-07, a new ticket with a measurable goal for a movie-list request. Show one filter event and keep routine SQL quiet.

**Minute 2 · Set a boundary.** Find LOG-01 in the [original backlog](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/555803f0564fe4668621344bdb3995f93a103b47/docs/backlog/TODO-LOGGING.md#log-01-debug-pagination). Which document tells the agent when to stop, and who can change that decision?

**Minute 3 · Verify with TDD.** A caller asks for 200 items. The API caps the page size at 100. What should the log show? Write the prediction as a test before changing the code.

- **Red.** The test expects one event with both numbers. It fails because the event is missing.
- **Green.** Add the event. The test now confirms 200 requested and 100 effective.
- **Refactor.** Improve the logging code to address an analyzer warning. Rerun the same test to check that the behavior holds.

**Minute 4 · Learn from atomic commits.** Open the [LOG-01 Git exercise](agentic-ai-session-log.md#4-follow-one-ticket-through-git). Each commit answers one question. How did we observe the event? What changed? How did we verify it? Pause before each diff and predict what you’ll find.

**Minute 5 · Challenge the result.** Show the [feedback exchange](agentic-ai-session-log.md#5-turn-feedback-into-another-ticket). Why did we need another ticket after the tests passed?

## Which Markdown files guide the work?

Follow the arrows from the rules and template to the record of what actually happened. Blue boxes are Markdown files. The other boxes show decisions and actions.

```mermaid
flowchart TD
    Rules["AGENTS.md<br/>Working agreements"] --> Tickets
    Ice["ICE-BACKLOG.md<br/>Score and describe tasks"] --> Tickets
    Tickets["TODO-LOGGING.md<br/>Tickets and acceptance criteria"] --> Approval{"Developer<br/>approval?"}
    Approval -->|Revise| Tickets
    Approval -->|Approved| Tests["TDD for verification<br/>Red, green, refactor"]
    Tests --> Git["Atomic commits for learning<br/>One decision at a time"]
    Git --> Evidence["TODO-LOGGING.md<br/>Test results and commit IDs"]
    Evidence --> Demo["agentic-ai-demo.md<br/>Lifecycle and file map"]
    Guides["mermaid.md and docfx.md<br/>Draw and preview"] --> Demo
    Demo --> History["agentic-ai-session-log.md<br/>Decisions and feedback"]
    History --> Feedback["Developer feedback"]
    Feedback -->|New ticket| Tickets
    classDef file fill:#dbeafe,stroke:#2563eb,color:#172554
    class Rules,Ice,Tickets,Evidence,Demo,Guides,History file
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
| [mermaid.md](mermaid.md) and [docfx.md](docfx.md) | Write the diagrams in Markdown and preview the generated documentation. The [session log](agentic-ai-session-log.md) records the decisions someone else can replay. |

The GitHub links preserve the files available at the first checkpoint. To see how feedback changed the plan, compare that snapshot with LOG-07 in `docs/backlog/archive/TODO-LOGGING.md`.

**Try this prompt on your own project**

> Help me predict the behavior before you edit. Wait for my approval. Show me a test failing for the expected reason, make it pass and rerun it after refactoring. Keep each commit small and buildable. Let me explain each diff before you walk me through it.
