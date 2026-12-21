# A five-minute React checkpoint

## EALC in five minutes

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

Green marks your decisions, blue marks work you share with the agent and gold marks delegated work.

1. **Predict.** What will happen when the user clears a filter?
2. **Agree on scope.** Use the [ICE template](../templates/ICE-BACKLOG.md) to plan the feature and its documentation. Decide who writes the filter and who tests it.
3. **Verify with TDD.** Write a component test that types a query with no matches and then clears it. Confirm the test fails for the expected reason. Implement recovery, then refactor with the test passing.
4. **Review commits.** Compare the test and implementation with the prediction. Explain which value changes when the input clears.
5. **Try the result.** Follow the checkpoint below. Would a passing test tell you if keyboard focus disappeared?

## Which Markdown files guide the work?

```mermaid
flowchart TD
    Rules["AGENTS.md<br/>Working agreements"] --> Tickets
    Ice["ICE-BACKLOG.md<br/>Score and describe tasks"] --> Tickets
    Tickets["TODO-frontend.md<br/>Tickets and acceptance criteria"] --> Approval{"Do I<br/>approve?"}
    Approval -->|Revise| Tickets
    Approval -->|Approved| Tests["TDD for verification<br/>Red, green, refactor"]
    Tests --> Git["Atomic commits for learning<br/>One decision at a time"]
    Git --> Evidence["TODO-frontend.md<br/>Test results and commit IDs"]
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

Use [Mermaid](mermaid.md) to describe the flow and [DocFX](docfx.md) to preview it. Record feedback in the [session log](agentic-ai-session-log.md) and link the ticket in the [PR](agentic-ai-pull-request.md).

## Preparing a manual checkpoint

Copy the numbered steps into the relevant [ticket](../templates/ICE-BACKLOG.md). Adapt them to the actual page, scripts and fixture before handoff. This example assumes a Vite app with a course list at `/`, a field labelled **Filter courses** and a local fixture containing only **HTML**, **CSS** and **React**. It requires no account.

1. **Predict.** Which values must the component remember between renders? Write down the expected list after typing `re`, replacing it with `xyz` and clearing the field.
2. **Set up.** With dependencies installed, run `npm run dev -- --host 127.0.0.1 --port 5173 --strictPort` from the app directory. Open `http://127.0.0.1:5173/`. Expect all three courses. If the port is busy, stop and record the conflict.
3. **Match.** Use Tab to focus **Filter courses**. Confirm focus is visible. Type `re`. Only **React** should remain, demonstrating a case-insensitive match.
4. **Check the empty state.** Press Ctrl+A in the field and type `xyz`. Expect **No courses found** and no stale rows. Focus should remain in the field.
5. **Recover and reset.** Press Ctrl+A and Backspace. Expect all three courses and no empty-state message. Repeat at a viewport width of 360 CSS pixels and check for horizontal overflow. Restore the viewport, close the page and stop Vite with Ctrl+C.
6. **Reflect and decide.** Record actual results, differences and one decision about state ownership. Explain what would happen if the parent supplied a fourth item while the query stayed unchanged. Keep this checkpoint **In progress** and pause dependent work until the developer reports the result and explicitly approves continuing.

## Before React

For the first HTML exercise, use the same structure with a labelled required email input and a submit button on a local practice form. Predict what happens for `alex` and `alex@example.test`. Test with the keyboard, check which field receives focus on failure and reset the form. Specify the actual local page and safe submission behavior in the ticket.
