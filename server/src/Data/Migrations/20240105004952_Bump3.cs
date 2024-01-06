using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_workspaces_key",
                table: "workspaces");

            migrationBuilder.DropIndex(
                name: "ix_workspaces_name",
                table: "workspaces");

            migrationBuilder.DropIndex(
                name: "ix_workspaces_org_id",
                table: "workspaces");

            migrationBuilder.AlterColumn<JsonElement>(
                name: "data",
                table: "wf_data",
                type: "json",
                nullable: false,
                oldClrType: typeof(JsonElement),
                oldType: "jsonb");

            migrationBuilder.CreateIndex(
                name: "ix_workspaces_org_id_key",
                table: "workspaces",
                columns: new[] { "org_id", "key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_workspaces_org_id_name",
                table: "workspaces",
                columns: new[] { "org_id", "name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_workspaces_org_id_key",
                table: "workspaces");

            migrationBuilder.DropIndex(
                name: "ix_workspaces_org_id_name",
                table: "workspaces");

            migrationBuilder.AlterColumn<JsonElement>(
                name: "data",
                table: "wf_data",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(JsonElement),
                oldType: "json");

            migrationBuilder.CreateIndex(
                name: "ix_workspaces_key",
                table: "workspaces",
                column: "key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_workspaces_name",
                table: "workspaces",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_workspaces_org_id",
                table: "workspaces",
                column: "org_id");
        }
    }
}
