-- Run explicitly against a development or disposable database after applying MovieApi migrations.
-- Seeds 100 movies with a reserved title prefix for the ten-row Blazor grid.
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @lockResult int;
EXEC @lockResult = sys.sp_getapplock @Resource = N'MovieApi.PaginationPractice',
    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
IF @lockResult < 0
    THROW 50004, 'Could not acquire the pagination practice seed lock.', 1;

DECLARE @dramaId int = (SELECT [Id] FROM [Genres] WHERE [Name] = N'Drama');
DECLARE @documentaryId int = (SELECT [Id] FROM [Genres] WHERE [Name] = N'Documentary');
IF @dramaId IS NULL OR @documentaryId IS NULL
    THROW 50005, 'Apply the MovieApi genre migration before seeding pagination practice movies.', 1;

DECLARE @practice TABLE (
    [Number] int PRIMARY KEY,
    -- Match Movies.Title even when the database default collation differs.
    [Title] nvarchar(200) COLLATE Latin1_General_100_CI_AS_SC NOT NULL,
    [Duration] int NOT NULL
);
WITH numbers AS (
    SELECT 1 AS [Number]
    UNION ALL
    SELECT [Number] + 1 FROM numbers WHERE [Number] < 100
)
INSERT INTO @practice ([Number], [Title], [Duration])
SELECT [Number],
       N'Pagination practice ' + RIGHT(N'000' + CONVERT(nvarchar(3), [Number]), 3),
       80 + [Number]
FROM numbers;

-- Capture only movies inserted by this run so rerunning the script preserves existing assignments.
DECLARE @inserted TABLE ([MovieId] int PRIMARY KEY, [Duration] int NOT NULL);

INSERT INTO [Movies] ([Title], [Year], [Duration], [ContentRating], [CatalogVersion])
OUTPUT inserted.[Id], inserted.[Duration] INTO @inserted ([MovieId], [Duration])
SELECT practice.[Title], 2090, practice.[Duration], N'PG', NEWID()
FROM @practice AS practice
WHERE NOT EXISTS (
    SELECT 1 FROM [Movies] AS movie
    WHERE movie.[Year] = 2090 AND movie.[Duration] = practice.[Duration]
      AND (movie.[Title] = practice.[Title]
           -- The first version gave these two rows the same title.
           OR (practice.[Number] <= 2 AND movie.[Title] = N'Pagination practice 001 (title tie)'))
);

INSERT INTO [MovieGenres] ([MovieId], [GenreId])
SELECT [MovieId], @dramaId FROM @inserted
UNION ALL
SELECT [MovieId], @documentaryId FROM @inserted WHERE [Duration] <= 92;

COMMIT TRANSACTION;

SELECT COUNT(*) AS [MoviesAdded] FROM @inserted;
