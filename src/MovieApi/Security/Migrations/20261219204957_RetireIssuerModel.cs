using Microsoft.EntityFrameworkCore.Migrations;

namespace MovieApi.Security.Migrations;

/// <summary>
/// Retires the token issuer without dropping its data or changing Identity accounts.
/// </summary>
public partial class RetireIssuerModel : Migration
{
    private static readonly string[] Tables =
        ["OpenIddictScopes", "OpenIddictApplications", "OpenIddictAuthorizations", "OpenIddictTokens"];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema("retired");
        foreach (var table in Tables)
            migrationBuilder.RenameTable(name: table, schema: "auth", newSchema: "retired");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in Tables)
            migrationBuilder.RenameTable(name: table, schema: "retired", newSchema: "auth");
    }
}
