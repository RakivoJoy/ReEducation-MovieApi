# Frontend coursework

This repository uses the [Educational AI Development Lifecycle (EALC)](docs/guides/ealc.md) to practise frontend engineering. Each exercise pairs an observable result with a decision the developer should be able to explain.

```mermaid
block-beta
    columns 3
    goal("1 · Set a goal<br/>and predict") space plan("2 · Plan together<br/>and agree on scope")
    space titleBox["Educational AI<br/>Development Lifecycle"] space
    learn("4 · Review<br/>and reflect") space build("3 · Implement<br/>and test")
    goal --> plan
    plan --> build
    build --> learn
    learn --> goal
    classDef human fill:#d1fae5,stroke:#047857,color:#064e3b
    class goal,learn human
    style plan fill:#dbeafe,stroke:#2563eb,color:#172554
    style build fill:#fef3c7,stroke:#b45309,color:#78350f
    style titleBox fill:#172554,stroke:#60a5fa,stroke-width:3px,color:#ffffff,font-weight:bold,font-size:20px
```

## Start here

1. Copy the starter contents to the repository root, including [AGENTS.md](AGENTS.md), `docs/`, `docfx.json`, `.config/` and `.gitignore`. Skip generated `docs/_site/` output. Merge any existing setup instructions, tool manifest and ignore rules.
2. Start from a repository with an initial commit on `origin/main`. Follow the [branch policy](AGENTS.md#git-branch-policy) before making changes. Arrange a peer review before merging.
3. Choose an exercise and write your prediction. For tracked work, copy the [ICE template](docs/templates/ICE-BACKLOG.md) to `docs/backlog/TODO-frontend.md`, creating the directory as needed. Replace the placeholders and agree on the plan.
4. Use the [checkpoint example](docs/guides/agentic-ai-demo.md), capture [session notes](docs/guides/agentic-ai-session-log.md) when useful and prepare the [pull request](docs/guides/agentic-ai-pull-request.md).

## Course progression

| Topic | Question to investigate |
| --- | --- |
| Semantic HTML, accessibility, SEO and responsive CSS | What can I navigate with a keyboard before adding JavaScript? How do Grid and Flexbox behave as the viewport narrows? |
| JavaScript, TypeScript and Fetch | What happens when a server returns a 404 or unexpected JSON? |
| React, JSX, Vite and npm | Which values need state and which can I calculate from props and state? |
| JWT, testing and deployment | How does the UI recover from a rejected request? What changes in a production build? |

## Verification

For a standalone HTML exercise, open the exercise page locally. Check keyboard navigation, focus, heading structure and layout at narrow and wide widths. Record the page path, browser, inputs and observations.

Once an npm project exists, run `npm run` from the directory containing `package.json` to list scripts. Use the project's documented Node version. For a clean checkout with a matching `package-lock.json`, use `npm ci`. It replaces the existing dependency installation.

Use only entries that match the project. Replace this table with verified project commands when the app is created.

| Example command | Evidence |
| --- | --- |
| `npm run dev` | Open the printed local URL and perform the ticket steps. Stop with Ctrl+C. |
| `npm run lint` | Record reported issues. |
| `npm run typecheck` | Record TypeScript diagnostics if this script exists. |
| `npm test -- --run` | If the test script runs Vitest, confirm the expected tests ran once and record counts. |
| `npm run build` | Confirm a successful production build. Check the script to see whether it also checks types. |

Keep test, build and manual results separate. Report missing scripts as unavailable.

## Documentation

Use the [React, JavaScript and TypeScript comments guide](docs/guides/frontend-comments.md) for source documentation and editor hints.

Follow the [DocFX guide](docs/guides/docfx.md) to build the site and the [Mermaid guide](docs/guides/mermaid.md) to maintain the diagrams. Only the documentation build needs the .NET SDK.
