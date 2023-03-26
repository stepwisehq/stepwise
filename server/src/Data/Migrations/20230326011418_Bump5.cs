using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump5 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "org_id",
                table: "docs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "workspace_id",
                table: "docs",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "d9138894-63a0-4f40-bea8-8952034fc704", "AQAAAAIAAYagAAAAEMHAkFO1jlmScqESDhlxYEMKfS8QlumPkmGPQ0Ll21YWGBbMn1nQl8zYKUiVjZPR6Q==" });

            migrationBuilder.CreateIndex(
                name: "ix_docs_org_id",
                table: "docs",
                column: "org_id");

            migrationBuilder.CreateIndex(
                name: "ix_docs_workspace_id",
                table: "docs",
                column: "workspace_id");

            migrationBuilder.AddForeignKey(
                name: "fk_docs_orgs_org_id",
                table: "docs",
                column: "org_id",
                principalTable: "orgs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_docs_workspaces_workspace_id",
                table: "docs",
                column: "workspace_id",
                principalTable: "workspaces",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_docs_orgs_org_id",
                table: "docs");

            migrationBuilder.DropForeignKey(
                name: "fk_docs_workspaces_workspace_id",
                table: "docs");

            migrationBuilder.DropIndex(
                name: "ix_docs_org_id",
                table: "docs");

            migrationBuilder.DropIndex(
                name: "ix_docs_workspace_id",
                table: "docs");

            migrationBuilder.DropColumn(
                name: "org_id",
                table: "docs");

            migrationBuilder.DropColumn(
                name: "workspace_id",
                table: "docs");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "d574449d-cb66-4701-94e4-8b12a3d78793", "AQAAAAIAAYagAAAAEKAtE0PyJHhdBWGw7t1nRZwl3uwrWWu78Tj99PsbEVMbZmhnO+NjXR5rxf0Hd7I0DA==" });
        }
    }
}
