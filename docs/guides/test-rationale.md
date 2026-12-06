# Integration test rationale

These tests supplement ordinary create, read, update, and delete coverage. They arrange a specific failure or boundary, then check the HTTP result and any state that must survive it.

## Writes that overlap

`MovieApiTestHost.BeforeSave` runs an EF Core callback after the request reaches `SaveChangesAsync` and before that call sends its writes to SQL Server. Use a separate context or a separate host without the interceptor for the competing write. This makes the ordering explicit and keeps the competing save from invoking the same callback. The request still executes the real database write, so the test exercises SQL Server constraints and EF Core concurrency handling.

In `PostMovieActorReturnsNotFoundWhenActorDisappearsBeforeInsert`, the actor exists when the request checks it. An independent context deletes it at the save boundary. The insert then fails its foreign-key check. The test expects 404 and an empty cast table. A request that starts with an unknown actor returns the same status from the initial lookup and cannot exercise the constraint error handling.

| Test | What the arrangement exposes |
| --- | --- |
| `PostMapsSqlServerConstraintFailuresAfterAConcurrentWrite` | A competing insert establishes a cast link after the lookup, so the duplicate-key path must return 409 and preserve its role. The other theory case deletes the movie just before a review insert to check the foreign-key path. |
| `MovieWriteReturnsNotFoundWhenMovieIsDeletedBeforeSave` | An edit or delete has already loaded a real movie when it disappears. EF Core reports that the write affected no row, which the API maps to 404. |
| `ConcurrentGenreReplacementsCannotMergeTheirSelections` | Both requests start from the original version. A losing genre replacement could otherwise merge rows into the winner's genre set. The two cases have the losing edit either add the same new genre as the winner or retain the original one. |
| `LosingPatchCannotOverwriteAConcurrentEdit` | A details-only PATCH or a catalog PUT commits before the losing PATCH saves. Checking the persisted title, synopsis, and language catches partial writes and confirms that a details-only change advances the version. |
| `DuplicateTitleReturnsConflictIncludingWhenAnotherWriteWinsTheRace` | The winner can insert the title immediately before the request saves. This catches implementations that reject existing duplicates during lookup and then fail to handle a collision at save time. |
| `ConcurrentCreatesCompeteForTheLastReviewSlot` and `ConcurrentCastAssignmentsCompeteForTheTenthDocumentarySlot` | At nine rows both requests would have capacity if they counted independently. Holding the first request before its insert gives the second an opportunity to compete. A 201, a 409, and exactly ten persisted rows together show the cap holds under contention. |
