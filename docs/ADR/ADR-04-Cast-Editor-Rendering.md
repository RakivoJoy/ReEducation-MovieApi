# ADR 04 · Cast editor rendering

## Context

The create and cast-edit pages submit server-rendered forms. Editors need to add and remove draft cast rows before submitting either form. The original implementation managed those rows with a JavaScript file.

## Decision

Use Interactive WebAssembly for the shared cast editor in `MovieApi.Client`. The catalog host prerenders it with the actor choices and initial cast rows. Once Blazor starts in the browser, C# manages the draft rows. The cast inputs use the HTML `form` attribute to submit with the movie form.

The enclosing pages submit those rows through their existing server-side forms. The host checks authorization, antiforgery, form data, and catalog rules before saving. An editor can also submit a separate actor form. That request uses the browser editor policy and antiforgery validation, then adds the saved actor to the draft cast. The client project has no references to the catalog service or data projects.

## Consequences

The cast editor downloads the .NET WebAssembly runtime and client assembly on first use. Adding and removing draft rows then happens in the browser. The row buttons become available once WebAssembly starts. Keep form fields indexed consecutively after removing a row so the server can bind the submitted list.
