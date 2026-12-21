# Maintain Mermaid diagrams

Use fenced `mermaid` blocks in Markdown. The [DocFX modern template](docfx.md) renders them in the browser. Choose a block diagram for the [EALC cycle](ealc.md), a flowchart for decisions and a sequence diagram for interactions over time. Give the reader a short explanation outside each diagram.

## Component data flow

In this example the parent owns the query. The input reports edits and the parent computes the visible courses. Use the actual component and prop names when documenting an implementation.

```mermaid
flowchart TD
    Page["CoursePage"] -->|query| Filter["CourseFilter"]
    Filter -->|onQueryChange| Page
    Page -->|visibleCourses| List["CourseList"]
```

## Event sequence

Follow one edit through the [controlled input example](frontend-comments.md). The list receives the filtered result from its parent.

```mermaid
sequenceDiagram
    actor Learner
    participant Filter as CourseFilter
    participant Page as CoursePage
    participant List as CourseList
    Learner->>Filter: Type re
    Filter->>Page: onQueryChange("re")
    Page->>Page: Update query and derive matches
    Page-->>Filter: Pass updated query
    Page-->>List: Pass matching courses
```

## Review a change

Use short stable node IDs and quote labels containing punctuation. Keep the EALC colors consistent. Green marks human decisions, blue marks shared work and gold marks delegated steps in the learning cycle. Label roles and decisions in words as well.

Compare arrows and labels with the code or workflow. Link to supporting evidence when available. Build the site and check the rendered diagrams for syntax errors, clipped labels and ambiguous arrows. If a diagram fails, isolate the smallest failing block and check the renderer used by the target site.
