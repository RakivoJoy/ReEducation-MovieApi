# Write comments for React, JavaScript and TypeScript

Give each new or changed exported component, custom hook or reusable function a short `/** ... */` summary immediately above its declaration. Start with the responsibility. Add a second sentence if a caller needs to know a constraint, error, default or side effect. Review the text when behavior changes.

## JavaScript and JSDoc

In plain JavaScript, JSDoc can provide type information for editor hints. Match parameter names exactly. Describe what happens at boundaries such as an empty query.

```js
/**
 * Matches a course title against a case-insensitive search.
 * @param {string} title - Course title as displayed.
 * @param {string} query - Leading and trailing spaces are ignored.
 * @returns {boolean} A blank query matches every title.
 */
export function matchesTitle(title, query) {
  return title.toLowerCase().includes(query.trim().toLowerCase());
}
```

## TypeScript

Let the signature carry the types. Use the comment for behavior that a reader cannot infer from `string` or `boolean`. Add `@throws` if callers need to handle a specific exception.

```ts
/**
 * Matches titles without regard to case.
 * A blank query restores the full list.
 */
export function matchesTitle(title: string, query: string): boolean {
  return title.toLowerCase().includes(query.trim().toLowerCase());
}
```

## React components and props

Explain who owns the state, when callbacks fire and any accessibility requirement the caller must satisfy. Put a prop-specific constraint beside that prop.

```tsx
type CourseFilterProps = {
  query: string;
  /** Receives the raw input, including spaces, on each edit. */
  onQueryChange: (value: string) => void;
};

/** Displays a controlled search field. The parent owns the query. */
export function CourseFilter({ query, onQueryChange }: CourseFilterProps) {
  return (
    <label>
      Filter courses
      <input
        type="search"
        value={query}
        onChange={event => onQueryChange(event.currentTarget.value)}
      />
    </label>
  );
}
```

## Hooks and inline decisions

For a custom hook, describe what it returns initially, what triggers updates and what happens on cleanup. For example, a search hook might say “Returns the latest completed search. Keeps the previous results while loading and ignores responses for superseded queries.” Use that wording only when the implementation and tests support it.

Use `//` inside a function and `{/* ... */}` inside JSX when a decision needs explanation. For example, `// Keep the live region mounted so assistive technology can announce changes.` explains a constraint. A comment saying “Update the query” beside `setQuery(value)` adds little.

## Check the result

Hover over the exported symbol at a call site in VS Code. Check that the summary, parameters and inferred types agree with the code. Verify stated behavior with examples or tests. The [DocFX site](docfx.md) publishes this guide. It does not extract these source comments.
