IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    CREATE TABLE [Actors] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [BirthYear] int NOT NULL,
        CONSTRAINT [PK_Actors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    CREATE TABLE [Movies] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(max) NOT NULL,
        [Year] int NOT NULL,
        [Genre] nvarchar(max) NOT NULL,
        [Duration] int NOT NULL,
        CONSTRAINT [PK_Movies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    CREATE TABLE [MovieActor] (
        [MovieId] int NOT NULL,
        [ActorId] int NOT NULL,
        [Role] nvarchar(200) NULL,
        CONSTRAINT [PK_MovieActor] PRIMARY KEY ([MovieId], [ActorId]),
        CONSTRAINT [FK_MovieActor_Actors_ActorId] FOREIGN KEY ([ActorId]) REFERENCES [Actors] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_MovieActor_Movies_MovieId] FOREIGN KEY ([MovieId]) REFERENCES [Movies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    CREATE TABLE [MovieDetails] (
        [Id] int NOT NULL IDENTITY,
        [Synopsis] nvarchar(max) NOT NULL,
        [Language] nvarchar(max) NOT NULL,
        [Budget] decimal(19,4) NOT NULL,
        [MovieId] int NOT NULL,
        CONSTRAINT [PK_MovieDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MovieDetails_Movies_MovieId] FOREIGN KEY ([MovieId]) REFERENCES [Movies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    CREATE TABLE [Reviews] (
        [Id] int NOT NULL IDENTITY,
        [ReviewerName] nvarchar(max) NOT NULL,
        [Comment] nvarchar(max) NOT NULL,
        [Rating] int NOT NULL,
        [MovieId] int NOT NULL,
        CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Reviews_Rating] CHECK ([Rating] BETWEEN 1 AND 5),
        CONSTRAINT [FK_Reviews_Movies_MovieId] FOREIGN KEY ([MovieId]) REFERENCES [Movies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    CREATE INDEX [IX_MovieActor_ActorId] ON [MovieActor] ([ActorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MovieDetails_MovieId] ON [MovieDetails] ([MovieId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    CREATE INDEX [IX_Reviews_MovieId] ON [Reviews] ([MovieId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127090738_InitialSqlServer'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127090738_InitialSqlServer', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202104142_AddMovieContentRating'
)
BEGIN
    ALTER TABLE [Movies] ADD [ContentRating] nvarchar(5) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202104142_AddMovieContentRating'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202104142_AddMovieContentRating', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206141651_NormalizeMovieGenres'
)
BEGIN
    ALTER TABLE [Movies] ADD [CatalogVersion] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206141651_NormalizeMovieGenres'
)
BEGIN
    CREATE TABLE [Genres] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) COLLATE Latin1_General_100_CI_AS_SC NOT NULL,
        CONSTRAINT [PK_Genres] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206141651_NormalizeMovieGenres'
)
BEGIN
    CREATE TABLE [MovieGenres] (
        [MovieId] int NOT NULL,
        [GenreId] int NOT NULL,
        CONSTRAINT [PK_MovieGenres] PRIMARY KEY ([MovieId], [GenreId]),
        CONSTRAINT [FK_MovieGenres_Genres_GenreId] FOREIGN KEY ([GenreId]) REFERENCES [Genres] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MovieGenres_Movies_MovieId] FOREIGN KEY ([MovieId]) REFERENCES [Movies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206141651_NormalizeMovieGenres'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Genres_Name] ON [Genres] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206141651_NormalizeMovieGenres'
)
BEGIN
    CREATE INDEX [IX_MovieGenres_GenreId] ON [MovieGenres] ([GenreId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206141651_NormalizeMovieGenres'
)
BEGIN
    EXEC(N'-- A primary key (PK) uniquely identifies a row. Movies and Genres each use Id as their PK.
    -- MovieGenres is the join table. Its composite PK (MovieId, GenreId) allows each pair once.
    -- Each foreign key (FK) requires an existing parent row and links to that parent by Id.
    -- Each parent can have many links. Together those two one-to-many relationships let a
    -- movie have several genres and let several movies share the same genre.
    -- Deleting a movie cascades to its links. A genre with existing links cannot be deleted.
    -- The unique index on Genres.Name prevents duplicate names under its case-insensitive
    -- collation. The GenreId index supports looking up links from the genre side.

    -- Trim legacy names and validate their storage size before copying them into nvarchar(100).
    DECLARE @whitespace nvarchar(25) = N'' '' + NCHAR(9) + NCHAR(10) + NCHAR(11)
        + NCHAR(12) + NCHAR(13) + NCHAR(133) + NCHAR(160) + NCHAR(5760)
        + NCHAR(8192) + NCHAR(8193) + NCHAR(8194) + NCHAR(8195) + NCHAR(8196)
        + NCHAR(8197) + NCHAR(8198) + NCHAR(8199) + NCHAR(8200) + NCHAR(8201)
        + NCHAR(8202) + NCHAR(8232) + NCHAR(8233) + NCHAR(8239) + NCHAR(8287) + NCHAR(12288);

    IF EXISTS (
        SELECT 1
        FROM [Movies]
        CROSS APPLY (VALUES (TRIM(@whitespace FROM [Genre]))) AS legacy([Name])
        WHERE DATALENGTH(legacy.[Name]) = 0 OR DATALENGTH(legacy.[Name]) > 200
    )
        THROW 50002, ''Movie genre migration requires nonblank legacy genre names of at most 100 characters.'', 1;

    -- Insert standard names first so legacy movies reuse the canonical spelling when possible.
    INSERT INTO [Genres] ([Name])
    VALUES (N''Documentary''), (N''Drama''), (N''Fantasy''), (N''Mystery''), (N''Science fiction'');

    -- The temporary mapping keeps one old genre name per movie while the new links are built.
    DECLARE @legacyGenres TABLE (
        [MovieId] int PRIMARY KEY,
        [Name] nvarchar(100) COLLATE Latin1_General_100_CI_AS_SC NOT NULL
    );
    INSERT INTO @legacyGenres ([MovieId], [Name])
    SELECT [Id], TRIM(@whitespace FROM [Genre])
    FROM [Movies];

    -- Group names case-insensitively and use a binary sort to choose a consistent spelling.
    INSERT INTO [Genres] ([Name])
    SELECT MIN(legacy.[Name] COLLATE Latin1_General_100_BIN2)
    FROM @legacyGenres AS legacy
    WHERE NOT EXISTS (SELECT 1 FROM [Genres] AS genre WHERE genre.[Name] = legacy.[Name])
    GROUP BY legacy.[Name];

    -- Resolve every old name to a genre ID before the migration drops the legacy column.
    INSERT INTO [MovieGenres] ([MovieId], [GenreId])
    SELECT legacy.[MovieId], genre.[Id]
    FROM @legacyGenres AS legacy
    INNER JOIN [Genres] AS genre ON genre.[Name] = legacy.[Name];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206141651_NormalizeMovieGenres'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Movies]') AND [c].[name] = N'Genre');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Movies] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Movies] DROP COLUMN [Genre];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206141651_NormalizeMovieGenres'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206141651_NormalizeMovieGenres', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206200810_EnforceUniqueMovieTitles'
)
BEGIN
    -- Hold writers until both the check and the schema change finish in the migration transaction.
    IF EXISTS (SELECT 1 FROM [Movies] WITH (TABLOCKX, HOLDLOCK) WHERE DATALENGTH([Title]) > 400)
        THROW 50010, 'Movie titles exceed the new 200-character storage limit. Review legacy titles and retry.', 1;

    IF EXISTS (
        SELECT 1 FROM [Movies]
        GROUP BY [Title] COLLATE Latin1_General_100_CI_AS_SC
        HAVING COUNT_BIG(*) > 1
    )
        THROW 50011, 'Movie titles collide under the new case-insensitive comparison. Review legacy titles and retry.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206200810_EnforceUniqueMovieTitles'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Movies]') AND [c].[name] = N'Title');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Movies] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Movies] ALTER COLUMN [Title] nvarchar(200) COLLATE Latin1_General_100_CI_AS_SC NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206200810_EnforceUniqueMovieTitles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Movies_Title] ON [Movies] ([Title]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206200810_EnforceUniqueMovieTitles'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206200810_EnforceUniqueMovieTitles', N'10.0.16');
END;

COMMIT;
GO
