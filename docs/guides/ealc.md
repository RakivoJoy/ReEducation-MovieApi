# Educational AI Development Lifecycle (EALC)

EALC is this project's way of learning software engineering while working with an AI agent. Each change starts with two questions. **What should the software do? What should I be able to explain afterwards?**

The developer decides what to delegate, predicts the outcome and checks the result. The agent can investigate, suggest alternatives, implement an agreed change and run tests. A human reviewer independently decides whether to approve the pull request (PR).

## Follow one change through the cycle

Start at the top left and follow the arrows clockwise. **Green** marks decisions and observations you make yourself. **Blue** marks work you share with the agent. **Gold** marks work the agent can perform autonomously within the approved plan.

```mermaid
block-beta
    columns 5
    goal("1 · Choose a<br/>learning goal") space predict("2 · Predict and<br/>investigate") space plan("3 · Plan<br/>the work")
    space:5
    feedback("8 · Give<br/>feedback") space core["EALC<br/>Educational AI<br/>Development<br/>Lifecycle"] space approve("4 · Approve<br/>the plan")
    space:5
    tryIt("7 · Try the result<br/>yourself") space record("6 · Record<br/>each step - atomic ") space test("5 · Test the<br/>prediction - TDD ")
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

1. **Choose a learning goal.** Pick a decision you want to understand. For example, where should an application enforce a permission if someone can bypass the edit form?
2. **Predict and investigate.** Write down what you expect before asking the agent for an answer. Trace the existing code together. Ask the agent to challenge your prediction and point to evidence.
3. **Plan the work.** Use the [ICE backlog template](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/docs/templates/ICE-BACKLOG.md) to rank tickets by impact, confidence and ease. Define acceptance criteria, dependencies and a documentation ticket covering each delivery.
4. **Approve the plan.** Decide what to implement yourself, what the agent may change and when it must stop. Put the prediction, repeatable steps, expected results and cleanup in each [manual checkpoint](agentic-ai-demo.md#preparing-a-manual-checkpoint).
5. **Test the prediction - TDD.** For a behavior change, start with a failing test when practical. Check why it fails, make the smallest change that passes, then improve the code and rerun the tests. Use the [testing strategy](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/tests/README.md) to choose the right level of coverage.
6. **Record each step - atomic commits.** Review the staged diff and relevant checks before committing. Keep each step buildable and small enough to explain. Follow the [atomic commit rules](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/AGENTS.md#atomic-commits-for-backlog-work) for tracked work.
7. **Try the result yourself.** Compare an allowed action with a denied one. In the permissions example, submit an edit directly as a user without permission, then read the record again. Can you explain both the response and why the stored value stayed unchanged?
8. **Give feedback.** Record what surprised you, the evidence and what you would change. Keep a manual checkpoint **In progress** until you report the outcome and explicitly approve continuing. Turn a remaining gap into a focused follow-up or the next learning goal.

## Which files guide the work?

Start with the working agreement and the backlog template. The ticket connects the plan to the evidence a reviewer can check later.

```mermaid
flowchart TD
    Rules["AGENTS.md<br/>Branch, identity and approval rules"] --> Ticket
    Template["docs/templates/ICE-BACKLOG.md<br/>Priorities and acceptance criteria"] --> Ticket
    Ticket["docs/backlog/TODO-*.md<br/>Active ticket and learning goal"]
    Ticket --> Tests["tests/README.md<br/>Choose the test coverage"]
    Ticket --> Demo["agentic-ai-demo.md<br/>Prepare the manual checkpoint"]
    Ticket --> Docs["docfx.md<br/>Build and check the guides"]
    Tests --> Run["local-development.md<br/>Run the verification steps"]
    Run --> Evidence
    Demo --> Evidence
    Docs --> Evidence
    Evidence["Update the ticket<br/>Results, feedback and approval"] --> Review["agentic-ai-pull-request.md<br/>Prepare the review"]
    Evidence -->|Backlog closed| Archive["docs/backlog/archive/<br/>Keep the completed record"]
    style Ticket fill:#dbeafe,stroke:#2563eb,color:#172554
    style Evidence fill:#d1fae5,stroke:#047857,color:#064e3b
```

Use the [local verification instructions](local-development.md#run-verification) to reproduce test results and the [DocFX guide](docfx.md) to check documentation. The [PR walkthrough](agentic-ai-pull-request.md) shows how to present the evidence.

## Keep personal and agent commits separate

The [working agreement](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/AGENTS.md) defines how MovieApi records contributions. Personal and agent commits can share a work branch and a PR. Keep their changes in separate commits so a reviewer can follow who did what.

| Who creates the commit? | How to record it |
| --- | --- |
| Developer | Stage your own changes and commit with your personal Git identity. Describe your contribution in the subject. Reserve the `Codex:` prefix for the agent. |
| Codex | Use `Codex <codex@local.invalid>` as both author and committer for that command only. Start the subject with `Codex:`. Follow the [identity checks and hook setup](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/AGENTS.md#codex-commit-identity). |

For example, you might commit a regression test that reproduces a bug. Codex can then commit the fix under its own identity. If you both edited the same file, use `git add -p` to select your changes and `git diff --cached` to check them. Ask the agent to leave your edits untouched. For [interactive work outside a ticket](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/AGENTS.md#interactive-work-outside-the-backlog), Codex leaves edits uncommitted unless asked to commit.

## Take the change through pull request review

**Approving a plan authorizes work. Accepting a checkpoint allows work to continue. Approving a PR is a separate review of the proposed merge.**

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

1. **Prepare the branch.** Follow the [branch and publishing instructions](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/main/AGENTS.md#git-branch-policy). Work off `main` on a separate branch. Check its upstream, fetch the latest `origin/main` and inspect the proposed commits and combined diff.

   ```powershell
   git status --short --branch
   git branch -vv
   git fetch origin main
   git log --format="%h | author %an | committer %cn | %s" origin/main..HEAD
   git diff origin/main...HEAD
   ```

2. **Open the PR.** Push to the same-named work branch on `origin`. Select that branch as the head and `main` as the base. Explain the problem, your decisions, what the agent contributed, what you verified personally and where you want scrutiny.
3. **Check the latest revision.** Inspect the actual CI jobs. In MovieApi the build skips tests. Use `run-tests` for the suite and `gen-docfx` for a [documentation preview](docfx.md). Record skipped or failed checks explicitly.
4. **Request independent human review.** The PR author owns the proposal, including agent commits. A different human reviewer inspects **Commits** for individual decisions and **Files changed** for the combined effect. The reviewer can request changes or approve. A separate Git identity for Codex does not make the PR author an independent reviewer. Agent feedback cannot grant human approval.
5. **Resolve feedback and merge.** Add focused follow-up commits under the correct identity, rerun checks and request another review when needed. Merge through GitHub only after the required checks and reviews are satisfied. Try the merged behavior and record what you learned.

## See the cycle in practice

Follow the [five-minute logging demo](agentic-ai-demo.md), compare predictions with the [session log](agentic-ai-session-log.md), then use the [PR walkthrough](agentic-ai-pull-request.md) to review two deliveries from the same branch.
