# EALC - From atomic commits to a reviewed pull request

I can explain a test and still miss a problem in the finished feature. In our [MovieApi session](agentic-ai-session-log.md), 275 tests passed before I tried the demo and found the terminal too noisy to follow.

**I use TDD to verify a prediction, atomic commits to learn one change at a time and a pull request to review the whole result with someone else.**

## My five-minute PR demo

### Minute 1 · What am I asking someone to accept?

A pull request (PR) proposes changes from one branch into another. It gives a reviewer a place to inspect the changes, ask questions and see automated checks before the merge.

```mermaid
flowchart TD
    Open["I push my commits and open a PR into main"] --> CI["GitHub Actions runs the build"]
    CI --> Check{"Did the checks I need<br/>run and pass?"}
    Check -->|Skipped| Labels["I request tests or docs<br/>with the relevant PR label"]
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

I ask my peer to follow the **Skipped** and **Failed** paths. Which one might I resolve without changing a line of code?

I used the same branch, `docs/agentic-ai-demo`, for two PRs into `main`. I open them side by side and ask a peer to predict which one changed the running application.

| Pull request | What I look for |
| --- | --- |
| [#42](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/42) | The logging changes and tests behind the original demo. Can I explain why I requested quieter output? |
| [#43](https://github.com/RakivoJoy/ReEducation-MovieApi/pull/43) | The follow-up walkthrough, session log and DocFX changes. Can someone follow the lesson without reading the whole history? |

The branch name stayed the same. The first merge changed what was already in `main`, so the second PR had a different scope.

### Minute 2 · Prepare the handoff

Before I publish a new change, I check my branch, its upstream and the proposed diff against a freshly fetched `origin/main`.

```powershell
git status --short --branch
git branch -vv
git fetch origin main
git log --oneline origin/main..HEAD
git diff --stat origin/main...HEAD
```

I expect this branch to track `origin/docs/agentic-ai-demo`. The diff includes committed work only. If the branch has already merged and I have no new commits, an empty comparison makes sense.

Once I have reviewed and pushed my commits, I select **base** `main` and **head** `docs/agentic-ai-demo`. I write the description around a decision I want the reviewer to check. Here is how I would describe LOG-07 from PR #42.

> **Problem.** I couldn't pick out a single filter event in the terminal.
>
> **Change.** I narrowed Development tracing to MovieRepository and reduced routine SQL output.
>
> **Evidence.** The integration test checks for one filter event and verifies that SQL warnings remain enabled.
>
> **Review question.** Can you spot the active filter on a single request without changing the launch command?

### Minute 3 · Did the tests actually run?

Continuous integration (CI) runs checks on a shared runner. I open **Checks** for the latest commit and ask my peer what a green **Build** proves.

| Check | How this repository runs it | What I inspect |
| --- | --- | --- |
| Build | The [Verify workflow](https://github.com/RakivoJoy/ReEducation-MovieApi/blob/0bf00bbf3f1d1993af66999e7f69958ff2b82a4f/.github/workflows/verify.yml) runs the verification script with `-SkipTests`. | Build errors and warnings. |
| xUnit tests | I add the `run-tests` label to request the suite on a PR. | The test step, totals, failures and skips. |
| Generate DocFX | I add `gen-docfx` to request a [documentation preview](docfx.md). | The generated artifact, navigation, diagrams and links. |

**A skipped job gives me no test result.** These are the workflow rules. To find out which checks ran on a particular PR, I inspect its actual run.

### Minute 4 · Switch between commits and the whole change

In **Commits**, I use the [LOG-01 exercise](agentic-ai-session-log.md#4-follow-one-ticket-through-git) to predict the controller change from its test. Then I switch to **Files changed** to see how those decisions fit together.

For a repeatable local comparison, I use the two merge commits. These commands work even after the branch has moved on.

```powershell
git show 28df237 -- tests/MovieApi.IntegrationTests/DevelopmentLoggingTests.cs
git diff --stat 'ef6220b^1' ef6220b
git diff --stat '0bf00bb^1' 0bf00bb
```

The first command isolates a test. The next two compare each merge with its first parent, the previous state of `main`. I ask which change would be hardest to notice by reading only the test.

I can ask Codex for another perspective before inviting a peer to review.

> Review the diff against the ticket. Find one way the tests could pass while the demo still fails for a learner. Point to the relevant code and suggest a check I can repeat. Leave the files unchanged.

### Minute 5 · Decide whether to merge

Before I ask a reviewer to approve my PR, I check that I can answer four questions.

- [ ] What did I change, and why did I choose this approach?
- [ ] Which test would catch a regression? What still needs a person to try it?
- [ ] Did the relevant checks run against the latest change?
- [ ] What risk remains, and how would I notice it?

If a reviewer finds a gap, I turn it into a concrete example, add a failing test where practical and push a focused follow-up commit. I explain the fix in the discussion and ask for another review. The reviewer decides whether to approve. I merge through GitHub only once the required reviews and checks are satisfied.

After the merge, I try the example again and record what I learned in the [session log](agentic-ai-session-log.md). That gives me the next question for my [EALC learning cycle](agentic-ai-demo.md).

**The tests told me that the expected event existed. Trying the demo told me whether I could find it.**
