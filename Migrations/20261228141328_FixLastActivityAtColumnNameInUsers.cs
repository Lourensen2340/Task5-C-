using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Task5.Migrations;

/// <inheritdoc />
public partial class _20261228141328_FixLastActivityAtColumnNameInUsers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "LastActivityAt",
            table: "users",
            newName: "last_activity_at");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "last_activity_at",
            table: "users",
            newName: "LastActivityAt");
    }
}
