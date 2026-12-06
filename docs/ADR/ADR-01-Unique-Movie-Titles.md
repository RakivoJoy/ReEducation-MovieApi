# ADR 01 · Unique movie titles

## Context

The exercise requires unique movie titles across the catalog. Create, edit, and PATCH requests can submit the same title concurrently. The legacy column has no enforced length or uniqueness.

## Decision

Store titles in a SQL Server `nvarchar(200)` column, matching the API's existing title limit. Use a unique index with the case-insensitive, accent-sensitive `Latin1_General_100_CI_AS_SC` collation. SQL Server treats trailing spaces as equivalent for this comparison. The API maps violations of the title index to HTTP 409 Problem Details, and the Blazor forms show the conflict on the title field.

## Consequences

The index arbitrates concurrent requests across application instances. The migration stops on a title collision or a value that exceeds 400 bytes of UTF-16 storage and keeps the original data. Check a copy of the target database before rollout. These queries show the rows and title groups that need review.

```sql
SELECT [Id], [Title]
FROM [Movies]
WHERE DATALENGTH([Title]) > 400;

SELECT [Title] COLLATE Latin1_General_100_CI_AS_SC AS [Title], COUNT_BIG(*) AS [Count]
FROM [Movies]
GROUP BY [Title] COLLATE Latin1_General_100_CI_AS_SC
HAVING COUNT_BIG(*) > 1;
```

Decide how to rename affected movies with the catalog owner before retrying the migration.
