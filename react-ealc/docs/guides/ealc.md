# Educational AI Development Lifecycle (EALC)

Start with two questions. **What should the user be able to do? What should I be able to explain afterwards?**

## Follow one change through the cycle

Read clockwise from the top left. Green marks developer decisions, blue marks shared work and gold marks work the agent can perform within the approved plan.

```mermaid
block-beta
    columns 5
    goal("1 · Choose a<br/>learning goal") space predict("2 · Predict and<br/>investigate") space plan("3 · Plan<br/>the work")
    space:5
    feedback("8 · Give<br/>feedback") space core["EALC<br/>Educational AI<br/>Development<br/>Lifecycle"] space approve("4 · Approve<br/>the plan")
    space:5
    tryIt("7 · Try the result<br/>yourself") space record("6 · Make atomic<br/>commits") space test("5 · Test the<br/>prediction with TDD")
    goal --> predict
    predict --> plan
    plan --> approve
    approve --> test
    test --> record
    record --> tryIt
    tryIt --> feedback
    feedback --> goal
    classDef human fill:#d1fae5,stroke:#047857,color:#064e3b
    classDef shared fill:#dbeafe,stroke:#2563eb,color:#172554
    classDef agent fill:#fef3c7,stroke:#b45309,color:#78350f
    class goal,approve,tryIt,feedback human
    class predict,plan shared
    class test,record agent
    style core fill:#172554,stroke:#172554,color:#ffffff,font-weight:bold
```

1. **Choose a learning goal.** For a course catalogue, explain why a filtered list can stay in sync as the search term changes.
2. **Predict and investigate.** Sketch what happens when you type, clear the field or receive updated items. Trace the existing data flow with the agent. Identify evidence that would disprove your prediction.
3. **Plan together.** Rank the work using the [ICE template](../templates/ICE-BACKLOG.md). Include prerequisites, observable acceptance criteria, a documentation ticket and any manual checkpoint.
4. **Approve the plan.** Decide which part you will implement, what the agent can do and where it must pause. For example, write the filter yourself and delegate a review of edge cases.
5. **Test the prediction.** Reproduce the failure first when practical. Make one small change and rerun the check. For a static page, a repeatable keyboard check can demonstrate the behavior. For React, a component test can exercise typing and clearing.
6. **Record each step.** Review the staged diff and [verification results](../../README.md#verification). Keep personal and agent changes in separate [atomic commits](../../AGENTS.md#atomic-commits-for-backlog-work).
7. **Try it yourself.** Follow the [checkpoint](agentic-ai-demo.md) without relying on chat history. Compare the normal path with an empty result or error and test recovery.
8. **Give feedback.** Explain any difference between prediction and observation. Record evidence and approval in the ticket. Use the [session log](agentic-ai-session-log.md) for a longer reflection. Turn a remaining gap into the next question.

## Who decides?

The developer approves the plan and decides whether a manual checkpoint is complete. The agent can run checks and prepare evidence. A different human reviews the [pull request](agentic-ai-pull-request.md). Each decision covers a different stage of the work.

## Which files guide the work?

```mermaid
flowchart TD
    Rules["AGENTS.md<br/>Branch, identity and approval rules"] --> Ticket
    Template["docs/templates/ICE-BACKLOG.md<br/>Priorities and acceptance criteria"] --> Ticket
    Ticket["docs/backlog/TODO-*.md<br/>Active ticket and learning goal"]
    Ticket --> Tests["AGENTS.md<br/>Choose the test coverage"]
    Ticket --> Demo["agentic-ai-demo.md<br/>Prepare the manual checkpoint"]
    Ticket --> Docs["docfx.md<br/>Build and check the guides"]
    Tests --> Run["README.md<br/>Run the verification steps"]
    Run --> Evidence
    Demo --> Evidence
    Docs --> Evidence
    Evidence["Update the ticket<br/>Results, feedback and approval"] --> Review["agentic-ai-pull-request.md<br/>Prepare the review"]
    Evidence -->|Backlog closed| Archive["docs/backlog/archive/<br/>Keep the completed record"]
    style Ticket fill:#dbeafe,stroke:#2563eb,color:#172554
    style Evidence fill:#d1fae5,stroke:#047857,color:#064e3b
```

Use the [Mermaid guide](mermaid.md) when diagrams change and [DocFX](docfx.md) to verify the site.

## Keep personal and agent commits separate

Commit your own changes with your personal Git identity. Codex follows the [identity checks](../../AGENTS.md#codex-commit-identity). When you both edit the same file, select your changes with `git add -p` and inspect `git diff --cached` before committing. For [interactive work](../../AGENTS.md#interactive-work-outside-the-backlog), Codex leaves edits uncommitted unless asked.

## Take the change through pull request review

```mermaid
flowchart TD
    Personal["Developer commits<br/>Personal Git identity"] --> Branch
    Agent["Agent commits<br/>Codex identity and prefix"] --> Branch
    Branch["Work branch"] --> PR["Author opens a PR into main"]
    PR --> CI{"Did the required checks<br/>run and pass?"}
    CI -->|Skipped| Request["Request the missing checks"]
    Request --> CI
    CI -->|Failed| Fix["Push a focused fix<br/>under the correct identity"]
    Fix --> CI
    CI -->|Passed| Review{"Does an independent<br/>human reviewer approve?"}
    Review -->|Changes requested| Fix
    Review -->|Approved| Merge["Confirm merge requirements<br/>and merge through GitHub"]
    Merge --> Learn["Try the merged change<br/>and record what you learned"]
    style Personal fill:#d1fae5,stroke:#047857,color:#064e3b
    style Agent fill:#dbeafe,stroke:#2563eb,color:#172554
    style PR fill:#172554,stroke:#60a5fa,stroke-width:4px,color:#ffffff,font-weight:bold
    style Review fill:#fef3c7,stroke:#b45309,color:#78350f
```

Follow the [PR walkthrough](agentic-ai-pull-request.md) to inspect the branch, check the evidence and request human review.
