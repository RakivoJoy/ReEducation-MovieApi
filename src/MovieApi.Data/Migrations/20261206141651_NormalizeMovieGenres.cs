using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieApi.Migrations
{
    /// <summary>Backfills reusable genre assignments before removing the legacy movie genre column.</summary>
    public partial class NormalizeMovieGenres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CatalogVersion",
                table: "Movies",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "Genres",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Latin1_General_100_CI_AS_SC")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Genres", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MovieGenres",
                columns: table => new
                {
                    MovieId = table.Column<int>(type: "int", nullable: false),
                    GenreId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovieGenres", x => new { x.MovieId, x.GenreId });
                    table.ForeignKey(
                        name: "FK_MovieGenres_Genres_GenreId",
                        column: x => x.GenreId,
                        principalTable: "Genres",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovieGenres_Movies_MovieId",
                        column: x => x.MovieId,
                        principalTable: "Movies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Genres_Name",
                table: "Genres",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovieGenres_GenreId",
                table: "MovieGenres",
                column: "GenreId");

            const string backfill = """
                -- A primary key (PK) uniquely identifies a row. Movies and Genres each use Id as their PK.
                -- MovieGenres is the join table. Its composite PK (MovieId, GenreId) allows each pair once.
                -- Each foreign key (FK) requires an existing parent row and links to that parent by Id.
                -- Each parent can have many links. Together those two one-to-many relationships let a
                -- movie have several genres and let several movies share the same genre.
                -- Deleting a movie cascades to its links. A genre with existing links cannot be deleted.
                -- The unique index on Genres.Name prevents duplicate names under its case-insensitive
                -- collation. The GenreId index supports looking up links from the genre side.

                -- Trim legacy names and validate their storage size before copying them into nvarchar(100).
                DECLARE @whitespace nvarchar(25) = N' ' + NCHAR(9) + NCHAR(10) + NCHAR(11)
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
                    THROW 50002, 'Movie genre migration requires nonblank legacy genre names of at most 100 characters.', 1;

                -- Insert standard names first so legacy movies reuse the canonical spelling when possible.
                INSERT INTO [Genres] ([Name])
                VALUES (N'Documentary'), (N'Drama'), (N'Fantasy'), (N'Mystery'), (N'Science fiction');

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
                INNER JOIN [Genres] AS genre ON genre.[Name] = legacy.[Name];
                """;

            // Defer binding the legacy column so the idempotent script also parses after it was dropped.
            migrationBuilder.Sql("EXEC(N'" + backfill.Replace("'", "''", StringComparison.Ordinal) + "');");
            migrationBuilder.DropColumn(
                name: "Genre",
                table: "Movies");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Genre",
                table: "Movies",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            // The old schema can recover a single assignment. Refuse a downgrade that would discard assignments.
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT movie.[Id]
                    FROM [Movies] AS movie
                    LEFT JOIN [MovieGenres] AS assignment ON assignment.[MovieId] = movie.[Id]
                    GROUP BY movie.[Id]
                    HAVING COUNT(assignment.[GenreId]) <> 1
                )
                    THROW 50003, 'Downgrading requires exactly one genre assignment per movie.', 1;

                UPDATE movie
                SET [Genre] = genre.[Name]
                FROM [Movies] AS movie
                INNER JOIN [MovieGenres] AS assignment ON assignment.[MovieId] = movie.[Id]
                INNER JOIN [Genres] AS genre ON genre.[Id] = assignment.[GenreId];
                """);

            migrationBuilder.DropTable(
                name: "MovieGenres");

            migrationBuilder.DropTable(
                name: "Genres");

            migrationBuilder.DropColumn(
                name: "CatalogVersion",
                table: "Movies");
        }
    }
}
