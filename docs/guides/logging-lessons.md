# Where should MovieApi log an event?

Choose the level by asking how much attention the event needs. Choose the location by asking **what can this code prove right now?** The same layer can emit several levels.

## Follow a read request

Try `GET /api/movies?genre=Drama&pageSize=200`. Before running it, predict where the value 200 disappears.

**Trace · A, controller.** The controller knows a genre arrived. A whitespace-only genre can reach the controller and still be ignored by `MovieRepository.ListAsync`. To explain query construction, trace the branches that actually add predicates. A flag such as `GenreApplied` is enough. Avoid recording raw search terms.

**Debug · A and C, controller and repository.** Comparing values at both ends is a useful diagnostic technique. Here, `GetMovies` already has both values. It receives 200, then `ToPageRequest()` constructs a `PageRequest` whose constructor caps the size at 100. One structured event can show both. A page may contain fewer than 100 movies even when the effective size is 100.

## Follow a write request

**Information · C, repository.** Imagine the database rejects a duplicate title. `MovieRepository.Add` has already returned, so a “movie created” event there would be false. In `MovieCatalog.CreateWithCastAsync`, wait for `CompleteAsync` to succeed before logging the generated movie ID.

**Warning · C, data layer.** Two editors load the same cast. If the second editor submits an old version, `UpdateCastAsync` can reject it before saving. If another edit lands during the save, EF Core can detect the conflict instead. The service understands both outcomes. A warning is useful if lost editing work warrants investigation. For routine conflicts, consider Information or a counter.

## Follow a failure

**Error · E, every layer.** One timeout can pass through the repository, service, controller and host. Four exception records can look like four failures. Inspect the host's existing diagnostics first. Use one exception record for the failed request and correlate other activity by request ID.

**Critical · D, health checks.** A running host can report an unhealthy dependency. If initialization fails before `app.Run()`, the app cannot answer its own health endpoint. An external monitor can observe the outage. Startup code can explain the cause. Reserve Critical for failures that prevent the host from operating.

## Check your understanding

If a duplicate title prevents a save, should there be a creation event? Should that expected outcome count as an unhandled Error? Explain each answer using the point at which the application knows the result.

Return to the [agentic AI workflow walkthrough](agentic-ai-demo.md).
