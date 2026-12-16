# EALC walkthrough follow-up

Help peers understand the Educational AI Development Lifecycle through our MovieApi session. The developer approved both tickets. Keep the completed logging backlog archived.

## Prioritization

Score learning impact, confidence in the estimate and ease of delivery from 1 to 10. Higher means more useful, more certain or easier. ICE = Impact × Confidence × Ease. Follow the [ICE template](../../templates/ICE-BACKLOG.md).

| ID | Backlog item | Impact | Confidence | Ease | ICE | Status |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| EALC-01 | Introduce SDLC visually and correct the ADLC attribution | 10 | 10 | 9 | 900 | Done |
| EALC-02 | Separate the session log from the five-minute demo | 9 | 9 | 8 | 648 | Done |

## Backlog items

### EALC-01 Introduce SDLC visually and correct the ADLC attribution

Give a first-time reader enough context to follow the [EALC cycle](../../guides/agentic-ai-demo.md). Keep the explanation brief enough for the five-minute demo.

**Acceptance criteria**

- [x] Expand Software Development Life Cycle (SDLC) and link to the [illustrated stages](https://www.geeksforgeeks.org/software-engineering/software-development-life-cycle-sdlc/).
- [x] Replace the Google reference with [Agentic Development Lifecycle (ADLC)](https://www.agenticlifecycle.ai/). Explain how automated evidence and human decisions relate to this session's approval and feedback.
- [x] Include [Mentimeter’s ADLC](https://adlc.mentimeter.com/) as a further reference that gave the developer confidence in the direction of EALC.
- [x] Identify EALC as our teaching adaptation. Check all three links and the rendered DocFX introduction.

**Completion** — All three references returned HTTP 200. Verified the introduction in the rendered DocFX page.

### EALC-02 Separate the session log from the five-minute demo

After EALC-01, keep the short explanation, cycle and file map in the main guide. Give peers a separate record of the decisions, checks and developer feedback.

**Acceptance criteria**

- [x] Move the dated session log, Git examples and feedback sequence to `docs/guides/agentic-ai-session-log.md`. Preserve the history and record this follow-up.
- [x] Link both pages to each other, update the timed walkthrough and file map, and register the session log in the [DocFX sidebar](../../guides/toc.yml).
- [x] Build DocFX, follow both links and verify the three Mermaid diagrams across the two pages.
- [x] Pause for developer feedback on whether the short demo works for a peer unfamiliar with SDLC.

**Completion** — 097eb59. Verified both DocFX pages, the two section links, return navigation and all three rendered diagrams. Release tests passed 281 cases with two existing skips. 22e07d8 applied developer feedback on TDD and atomic commits. Verified both updated diagrams in DocFX.
