using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MovieApi.Migrations
{
    /// <summary>
    /// Checks legacy titles before enforcing the catalog's case-insensitive unique index.
    /// </summary>
    public partial class EnforceUniqueMovieTitles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                -- Hold writers until both the check and the schema change finish in the migration transaction.
                IF EXISTS (SELECT 1 FROM [Movies] WITH (TABLOCKX, HOLDLOCK) WHERE DATALENGTH([Title]) > 400)
                    THROW 50010, 'Movie titles exceed the new 200-character storage limit. Review legacy titles and retry.', 1;

                IF EXISTS (
                    SELECT 1 FROM [Movies]
                    GROUP BY [Title] COLLATE Latin1_General_100_CI_AS_SC
                    HAVING COUNT_BIG(*) > 1
                )
                    THROW 50011, 'Movie titles collide under the new case-insensitive comparison. Review legacy titles and retry.', 1;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Movies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                collation: "Latin1_General_100_CI_AS_SC",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_Movies_Title",
                table: "Movies",
                column: "Title",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Movies_Title",
                table: "Movies");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                table: "Movies",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldCollation: "Latin1_General_100_CI_AS_SC");
        }
    }
}
