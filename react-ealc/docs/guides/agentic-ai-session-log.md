# EALC session log

Copy this entry for a learning session worth revisiting. Keep acceptance evidence and the developer's decision in the ticket. Link to it here to avoid maintaining two status records.

## [Date] · [Question]

- **Ticket and revision** — [Relative ticket link and commit, if available]
- **My prediction** — [What did I expect before asking for help?]
- **My contribution** — [What did I design, write or debug myself?]
- **Agent contribution** — [What did I delegate and what suggestion did I challenge?]
- **Observation** — [Concrete input, expected result, actual result and evidence]
- **Explanation** — [Why did it happen? What alternative did I consider?]
- **Next experiment** — [What small change could disprove my explanation?]

For the [filter exercise](agentic-ai-demo.md), try explaining why clearing the input restores every item. Then ask whether your explanation still holds when the source list changes. Leave unanswered questions open until you have evidence.

## Turn feedback into another ticket

This hypothetical exchange shows how a passing test can leave recovery untested. Record your own observations separately.

```mermaid
sequenceDiagram
    actor Dev as Me
    participant Agent as Coding agent
    participant Tests as Component tests
    Agent->>Dev: The empty state test passes
    Dev->>Agent: Clearing the field leaves the list empty
    Agent->>Tests: Test clearing an unmatched query
    Tests-->>Agent: Expected three courses but found none
    Note over Agent: After plan approval, derive matches from the full list
    Agent->>Tests: Repeat the recovery test
    Tests-->>Agent: All three courses return
    Agent-->>Dev: Request manual verification and approval
```
