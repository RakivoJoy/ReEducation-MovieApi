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

## Migration fixtures

Apply the exact older migration through EF Core's `IMigrator`, then use SQL to insert rows in that schema. The current entity model expects the new schema, and current API validation can prevent creating the legacy values the migration must handle. A fresh database that migrates successfully exercises schema creation with an empty catalog.

| Test | What the arrangement exposes |
| --- | --- |
| `UpgradeSharesGenresAndKeepsExistingMovieData` | Two old genre strings differ in case or surrounding whitespace. After the upgrade both movies must share one genre ID and retain their movie fields. |
| `InvalidLegacyGenreAbortsUpgradeAndCanBeCorrected` | A blank or oversized legacy genre stops the upgrade before its history advances. Correcting the source row and retrying proves the interrupted migration can run again. |
| `DowngradeRejectsLossOfMultipleAssignments` | A movie with two genre links cannot fit into the old single-genre column. The downgrade must fail and keep both links. |
| `UpgradeRejectsLegacyCollisionsAndOversizedTitles` | The old schema permits case and trailing-space variants or a title longer than 200 characters. The migration must report the specific incompatibility, preserve both stored titles, and succeed after correction. |

## Boundary fixtures

| Test | What the arrangement exposes |
| --- | --- |
| `ListPagesMoviesAndReportsTheEffectiveSize` | 101 reverse-ordered titles give a one-item final page with the 100-item cap. This catches counting after paging, sorting after slicing, or overflowing the offset for a very large page number. |
| `ReviewLimitUsesTheStoredYearAndTheClock` | The injected UTC clock fixes the release-year boundary. Starting one review below each cap checks that the last allowed insert succeeds and the next one returns a conflict. |
| `OlderMovieKeepsExistingReviewsAboveTheLimit` | The fixture creates a movie already over the cap, as can happen when a movie ages into the lower limit. The rejection must preserve all existing reviews. |
| `PatchValidatesTheFinalGenreAndBudgetTogether` | The patch adds Documentary before lowering the existing high budget. Success at exactly 1,000,000 requires validating the complete edit. Rejection above the limit must leave the genre and budget intact. |

## Coverage overlap

- Both rows of `PostMovieActorSavesRoleForNewAndExistingLinks` repeat the invalid-role and missing-resource checks. Those three requests do not depend on whether the target link already exists. The new-link and null-role cases still exercise different write paths.
- `TenthReviewIsCreatedAndEleventhReturnsConflict` and the 20-year case of `ReviewLimitUsesTheStoredYearAndTheClock` repeat the ordinary-cap statuses and row count. The first also checks the creation location and conflict Problem Details. The theory checks the exact age threshold against the older movie.
- The review policy unit cases and age-boundary API cases both check the selected cap. The unit cases isolate the service's policy from SQL Server. The API cases also verify the stored release year, injected clock, and persisted rows.
