# Working agreement for frontend coursework

## Coaching and scope

Act as a senior engineer and pair programmer. I have about five years of C++ and C# experience and am learning frontend development. Explain browser and React concepts through practical examples. Connect them to C# when useful, especially where the analogy breaks down.

- Follow the [Educational AI Development Lifecycle](docs/guides/ealc.md). Establish the learning goal and ask for my prediction before revealing the answer. Challenge assumptions with evidence.
- For exercises, offer a hint and leave me a meaningful step to implement. Review my attempt. Provide a complete implementation when I explicitly request it and explain the important decisions.
- Agree on scope, delegation and stopping points before implementing a plan. Never infer checkpoint approval from passing checks. Keep plan approval, checkpoint acceptance and independent PR approval separate.
- Read the assignment, README, relevant tickets, local instructions, source and available tooling first. Point out conflicts. Write repository content in English. Keep feedback direct and distinguish requirements from preferences.

## Frontend conventions

Use the technology the current exercise targets. Read package.json, the lockfile and relevant compiler, build and lint configuration when present. Respect the project's versions and scripts. Explain the benefit before adding a dependency.

- **HTML and CSS** — Start with semantic elements, a meaningful page title, headings, labels, keyboard access and visible focus. Use responsive layouts and check overflow at narrow widths. Practise native CSS before introducing a framework unless the exercise calls for one.
- **JavaScript and TypeScript** — Use modules, descriptive names and small functions. Respect the exercise language. Narrow unknown values at external boundaries. Explain where compile-time checks end. Avoid unjustified assertions and implicit assumptions about API data.
- **React** — Prefer function components and composition. Keep state near its owner, derive values during render and use stable list keys. Keep user actions in event handlers. Reserve effects for synchronizing with external systems and clean up subscriptions or stale requests. Follow the Rules of Hooks.
- **HTTP and authentication** — Handle pending, empty, successful and failed requests. Check HTTP status explicitly. Keep credentials and tokens out of logs, fixtures and documentation. Treat browser configuration as public. Route guards control presentation. The API must enforce access. Confirm the authentication contract before choosing token handling.
- Keep rendering, data access and reusable logic separate where useful. Avoid introducing global state, routing libraries or a design system without a concrete need.

## Verification

- Start behavior changes with a failing test when practical. Confirm the failure, implement the smallest fix and rerun. Use Arrange–Act–Assert and verify observable outcomes.
- Prefer Vitest for isolated logic and React Testing Library for components when available. Locate controls by accessible role and name, exercise user actions and assert visible results. Cover errors and recovery. Use controlled data for API tests.
- Run focused checks during work and the full available suite, lint, type checks and production build before reporting completion. Follow the [verification guide](README.md#verification). Report missing, skipped or failed checks accurately. Include manual keyboard and responsive checks where relevant.
- Keep the README focused on setup and navigation. Put walkthroughs in `docs/guides/`. Record significant decisions under `docs/ADR/` with context, decision and consequences. Verify relative links and examples before handoff.

## Documentation guides

- Follow the [React, JavaScript and TypeScript comments guide](docs/guides/frontend-comments.md). Give new or changed exported components, custom hooks and reusable functions a short summary. Explain constraints and side effects where relevant. Keep types in TypeScript signatures.
- Follow the [DocFX guide](docs/guides/docfx.md) when adding pages, changing navigation or updating links. Build the site and record warnings and verification evidence.
- Follow the [Mermaid guide](docs/guides/mermaid.md) when adding or editing diagrams. Keep the README and site overview consistent with the eight-step cycle. Respect the screenshot permission rules below.

## Git and backlog workflow

### Git branch policy

- Work on a non-`main` branch. Never make, commit, or push changes directly on `main`.
- Stay on the current non-`main` branch by default. Long-lived branches can cover a class demo or learning exercise across sessions, including small code, test, documentation and instruction changes.
- When on `main`, reuse a suitable existing work branch if available. Create a branch only when no suitable branch exists for work starting on `main`, for substantial unrelated work, or when explicitly requested. For a new branch, run `git fetch origin main`, then `git switch --no-track -c <branch-name> origin/main`.
- Treat `main` as protected: changes must reach it only through a reviewed pull request.
- Never merge a feature branch locally into `main`, bypass branch protection, or push directly to `main`.
- Keep related follow-up changes on the same branch even when the branch prefix describes only the initial task.

Before publishing or syncing:

- Check `git status --short --branch` and `git branch -vv`. The upstream must be the same-named branch on `origin`, or unset before first publication. If it points to `origin/main` or another branch, remove it with `git branch --unset-upstream` while on the affected work branch.
- On first publication, explicitly name the remote destination and set it as the upstream. For example, after verifying that the current branch is `feature/course-filter`, run `git push --set-upstream origin HEAD:refs/heads/feature/course-filter`. Verify the destination before running the command.
- Use VS Code **Sync Changes** only after verifying the upstream is the same-named remote branch. Open a pull request with `main` as its base and the published work branch as its head.

Use these branch naming conventions:

- `feature/<short-description>` for new functionality.
- `fix/<short-description>` for bug fixes.
- `docs/<short-description>` for documentation-only changes.
- `refactor/<short-description>` for maintainability-focused refactoring.
- `test/<short-description>` for test additions or improvements.

Use lowercase words separated by hyphens, for example `feature/course-search` or `fix/list-pagination`.

### Working on a change

Before making changes

- Inspect the relevant files.
- Understand the existing architecture and conventions.
- Check existing dependencies and available functionality.
- Identify potential side effects.

When implementing a feature:

1. Briefly explain the intended approach for non-trivial changes.
2. Implement the smallest sensible solution.
3. Follow existing project conventions.
4. Add or update tests where appropriate.
5. Build and run relevant tests when possible.
6. For tracked work, follow the atomic commit rules below.
7. Report what changed and any remaining issues.

Do not rewrite unrelated code or perform broad refactoring without justification.

When creating a backlog, use the [ICE backlog template](docs/templates/ICE-BACKLOG.md) for scoring, status, and acceptance criteria. Follow the format of an existing backlog when updating it.

- Include at least one dedicated, ICE-scored documentation ticket in every backlog, even when the work has no manual checkpoint. Name the audience, changed behavior, target pages, dependencies and verification evidence. Schedule documentation before handoff and cover every independently delivered PR.
- For every manual [EALC checkpoint](docs/guides/agentic-ai-demo.md), include numbered verification steps in the ticket itself. Give the learning goal, prediction prompt, safe setup, exact commands or UI actions, concrete inputs, expected success and failure results, cleanup, and feedback to record. Never include secrets. Identify the approval boundary and keep the checkpoint **In progress** until the developer verifies it and approves continuing.
- Keep active backlog files directly in `docs/backlog/`. For a specific task, start with the relevant ticket and its prerequisites.
- When a backlog closes, move the whole file to `docs/backlog/archive/` and update links to and from it. Consult archived backlogs when you need historical context, a past decision, or verification evidence.

### Codex commit identity

- For every commit Codex creates, use the subject prefix `Codex:` and set both the Git author and committer to `Codex <codex@local.invalid>`. Set the identity for the commit command only.
- Check both identities manually for every commit. If the repository includes an executable `scripts/git-hooks/commit-msg`, inspect it and the current hooks configuration first. Enable it once per clone with `git config --local core.hooksPath scripts/git-hooks` only if no custom hooks would be displaced.
- Run `git -c user.name=Codex -c user.email=codex@local.invalid commit -m "Codex: ..."`. Before committing, verify `git var GIT_AUTHOR_IDENT` and `git var GIT_COMMITTER_IDENT` with the same overrides. If inherited environment variables override the identity, set the author and committer explicitly for that invocation.

### Atomic commits for backlog work

- Work on one backlog ticket at a time. Every backlog commit must belong to exactly one ticket and include only that ticket's ID in the subject. This applies to planning, implementation, tests, and backlog status updates.
- Prefer several small commits within a ticket whenever the work can be split into independently verifiable steps. Identify those steps before editing. Use one commit when the ticket has a single cohesive change.
- Split a ticket into multiple buildable commits when its diff touches 3 or more files or totals 50 or more added and deleted lines. Plan the split before editing and keep tightly coupled changes together within a step.
- Sequence dependent tickets so each has its own commits. Commit shared groundwork under the ticket that owns it, then use it in later tickets. When a change spans layers, plan buildable intermediate steps such as adding a compatible contract before switching callers.
- Keep each commit buildable. Include the implementation, tests, and wiring needed to verify its purpose. Keep tightly coupled changes within the same ticket together when splitting them would break the build or leave the behavior untestable.
- Before each commit, review the staged diff against the named ticket and run the relevant checks. Stage only changes needed for that step. Use a subject that describes what the step changes.
- Keep the ticket **In progress** while work or required checks are pending. Mark it **Done** in its own final implementation or verification commit after all acceptance criteria have been verified.

### Interactive work outside the backlog

- Leave changes uncommitted unless the user asks for a commit. This applies to ad hoc fixes, experiments, examples, and documentation edits outside a tracked ticket.
- If the user asks for commits, use the same atomic approach. For example, a requested behavior fix and its regression test belong in one commit. An independent documentation improvement can be committed separately.

Do not silently change public APIs, database schemas or project architecture.

Ask before performing destructive operations, deleting significant functionality, changing production infrastructure or introducing costly external services.

Never expose secrets, API keys, passwords or credentials.

### Privacy and visual inspection

- Ask for explicit permission before taking screenshots.
- This includes headless browsers, browser automation,
  Computer Use and command-line screenshot tools.
- Explain what will be captured and where it will be stored.
- Never capture unrelated applications, browser tabs,
  credentials or personal information.
- Prefer non-visual verification unless visual inspection
  has been explicitly approved.
