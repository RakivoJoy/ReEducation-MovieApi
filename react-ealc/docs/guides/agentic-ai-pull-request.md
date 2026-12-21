# From a ticket to a reviewed pull request

```mermaid
flowchart TD
    Open["I push my commits and open a PR into main"] --> CI["I inspect the checks for this revision"]
    CI --> Check{"Did the checks I need<br/>run and pass?"}
    Check -->|Skipped| Labels["I request tests or docs<br/>that were skipped"]
    Labels --> CI
    Check -->|Failed| Fix["I investigate and push<br/>a focused follow-up commit"]
    Check -->|Yes| Review{"Does my reviewer<br/>approve the change?"}
    Review -->|Changes requested| Fix
    Fix --> CI
    Review -->|Approved| Merge["I confirm all requirements<br/>and merge through GitHub"]
    Merge --> Learn["I try the result and record what I learned"]
    classDef author fill:#d1fae5,stroke:#047857,color:#064e3b
    classDef checks fill:#dbeafe,stroke:#2563eb,color:#172554
    class Open,Fix,Labels,Merge,Learn author
    class CI,Check checks
    style Review fill:#fef3c7,stroke:#b45309,color:#78350f
```

Which checks actually ran? A successful frontend build alone cannot confirm that the component tests or [DocFX build](docfx.md) passed.

## Inspect the proposal

Follow the [publishing rules](../../AGENTS.md#git-branch-policy). Confirm the work branch and its upstream. Review personal and Codex contributions separately, then inspect the combined change.

```powershell
git status --short --branch
git branch -vv
git fetch origin main
git log --format="%h | author %an | committer %cn | %s" origin/main..HEAD
git diff --check origin/main...HEAD
git diff origin/main...HEAD
```

Check uncommitted changes separately. The comparison above covers committed work only. Complete the documentation ticket for this delivery and rerun [verification](../../README.md#verification) at the revision you intend to publish.

## PR description

- **Outcome and ticket** — What changed for the user? Link the ticket and describe the learning goal.
- **Decision** — What did you predict? What evidence led to the implementation?
- **Contributions** — What did you write, what did the agent do and what did you verify yourself?
- **Checks** — Give the revision, commands, results, skipped checks and manual observations. Include keyboard behavior and narrow layout when relevant.
- **Review request** — Ask one focused question. For example, can the displayed courses become stale when the parent replaces the list?

## Review and merge

Open the PR from the published work branch into `main`. Inspect the actual CI jobs on the latest revision. Identify any missing tests or checks. Ask an independent human to inspect both individual commits and the combined diff. A separate Codex identity supplies attribution only.

Address feedback in focused commits, repeat affected checks and request renewed review when needed. Merge through the hosting service after required checks and human approval. Confirm the merged behavior and record any follow-up learning goal.
