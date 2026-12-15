using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Server.src.Data.Migrations;

/// <inheritdoc />
public partial class _20261213002910_SetupAccountApproval : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "is_account_approved",
            table: "users",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "is_account_approved",
            table: "users");
    }
}
