# Write C# comments for DocFX and IntelliSense

Give every new or modified C# class and interface an explicit XML `<summary>`, including implementation and test classes. Describe its responsibility in one or two sentences and keep the summary to 2–3 lines unless more detail is requested. Review existing summaries when the type's responsibility changes. Use `<inheritdoc />` on members when inherited documentation is sufficient. Write a summary directly on the class or interface so DocFX has a type description to render.

For public members, use `param` for meaningful inputs and `returns` for observable results. Use `remarks` for extra context and `see` for related types. Match parameter names exactly. Keep text readable in IntelliSense.

```csharp
/// <summary>Assigns an actor a role in a movie.</summary>
/// <param name="movieId">The movie identifier.</param>
/// <returns>A <see cref="CastAssignmentResult"/> that describes the outcome.</returns>
/// <remarks>An existing cast link can be assigned a role while its role is null.</remarks>
```

Add an inline comment where a reader needs the reason behind a decision. In cast assignment, explain that checking for a null role in the update prevents a racing write from being overwritten. A simple assignment such as `Title = request.Title` needs no comment.
