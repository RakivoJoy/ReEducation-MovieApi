# Frontend coursework

Follow the [Educational AI Development Lifecycle](guides/ealc.md) from a prediction to a reviewed change.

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

Start with the [React checkpoint](guides/agentic-ai-demo.md). Record your prediction and observations in the [session log](guides/agentic-ai-session-log.md), then prepare a [pull request](guides/agentic-ai-pull-request.md).

Use the [DocFX guide](guides/docfx.md) to preview the site and the [Mermaid guide](guides/mermaid.md) to update diagrams.
