# [Backlog title]

[Describe the outcome this backlog supports and what work belongs in it.]

## Prioritization

Score each factor from 1 to 10 using the evidence available at triage.

- **Impact** measures how much completing the item would contribute to the backlog’s outcome. Use 1 for a small improvement and 10 for a major improvement.
- **Confidence** measures how well the evidence supports the expected impact and effort. Use 1 for an early hypothesis and 10 for strong evidence.
- **Ease** measures how straightforward the work is, including effort, risk, and dependencies. Use 1 for the hardest work and 10 for the easiest.

Calculate **ICE = Impact × Confidence × Ease**. Review higher-scoring open items first, taking dependencies and deadlines into account. Revisit scores when new evidence changes an estimate.

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| [DOC-ID] | Document [change] for [audience] | [1–10] | [1–10] | [1–10] | [Product] | Blocked |
| [ID] | [Short title] | [1–10] | [1–10] | [1–10] | [Product] | [Status] |

Use **Ready** for work that can start, **In progress** for active work, **Blocked** when a dependency prevents progress, **Later** for deferred work, and **Done** when the acceptance criteria have been verified.

## Backlog items

### [DOC-ID] Document [change] for [audience]

Every backlog needs a dedicated documentation ticket, even without a manual checkpoint. Choose a real ID and ICE score. Identify prerequisites and cover each independently delivered PR before handoff.

**Acceptance criteria**

- [ ] Update [target pages] for [changed behavior], with commands, expected outcomes and cleanup where applicable.
- [ ] Verify examples and links, check navigation and confirm commands match the project scripts. Build [DocFX](../guides/docfx.md) for site changes and check affected [Mermaid diagrams](../guides/mermaid.md). Record evidence without secrets.

**Completion** — [Record checks and links.]

### [ID] [Short title]

[Describe the problem, why it matters, and the smallest useful change. Record any dependency or assumption that affects the score.]

**Learning goal** — [What will I be able to explain?]

**Prediction** — [Record my expectation before investigation.]

**Ownership** — [My step, delegated work and approval boundary.]

**Acceptance criteria**

- [ ] [Describe an observable result and how to verify it.]

#### Manual checkpoint verification

For a manual checkpoint, include the instructions in the ticket before handing it to the developer. Omit this section for other tickets.

1. [State the learning goal and ask the developer to predict the result.]
2. [List prerequisites, safe test data, accounts, exact setup commands and starting URL. Keep credentials private.]
3. [Give numbered actions, concrete inputs and expected observable results for successful and denied or invalid cases.]
4. [Explain how to clean up or reset the test data and repeat the exercise.]
5. [Specify what evidence and feedback to record, what work is paused and whose approval resumes it.]

**Completion** — [Record checks, observations, developer feedback, any required approval and a link to the implementation.]
