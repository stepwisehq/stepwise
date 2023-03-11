using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "org_id",
                table: "runbooks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "workspace_id",
                table: "runbooks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "orgs",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orgs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "workspaces",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "text", nullable: false),
                    orgid = table.Column<int>(name: "org_id", type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_workspaces", x => x.id);
                    table.ForeignKey(
                        name: "fk_workspaces_orgs_org_id",
                        column: x => x.orgid,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "asp_net_user_claims",
                columns: new[] { "id", "claim_type", "claim_value", "user_id" },
                values: new object[] { 1, "org", "1", new Guid("b74ddd14-6340-4840-95c2-db12554843e5") });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "email_confirmed", "normalized_user_name", "password_hash", "security_stamp" },
                values: new object[] { "10b80ff0-be09-4379-bfd8-c1e21f40610a", true, "ADMIN", "AQAAAAIAAYagAAAAEPhaMa8KOyiecMjUeiqvxygeKwgZnHfGcaGv2gGMqq1hEzghUdnDvCfzrBcEYkY0Cw==", "b74ddd14-6340-4840-95c2-db12554843e5" });

            migrationBuilder.InsertData(
                table: "orgs",
                columns: new[] { "id", "name" },
                values: new object[] { 1, "StepWise" });

            migrationBuilder.CreateIndex(
                name: "ix_runbooks_org_id",
                table: "runbooks",
                column: "org_id");

            migrationBuilder.CreateIndex(
                name: "ix_runbooks_workspace_id",
                table: "runbooks",
                column: "workspace_id");

            migrationBuilder.CreateIndex(
                name: "ix_workspaces_org_id",
                table: "workspaces",
                column: "org_id");

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_orgs_org_id",
                table: "runbooks",
                column: "org_id",
                principalTable: "orgs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_workspaces_workspace_id",
                table: "runbooks",
                column: "workspace_id",
                principalTable: "workspaces",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_orgs_org_id",
                table: "runbooks");

            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_workspaces_workspace_id",
                table: "runbooks");

            migrationBuilder.DropTable(
                name: "workspaces");

            migrationBuilder.DropTable(
                name: "orgs");

            migrationBuilder.DropIndex(
                name: "ix_runbooks_org_id",
                table: "runbooks");

            migrationBuilder.DropIndex(
                name: "ix_runbooks_workspace_id",
                table: "runbooks");

            migrationBuilder.DeleteData(
                table: "asp_net_user_claims",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.DropColumn(
                name: "org_id",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "workspace_id",
                table: "runbooks");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "email_confirmed", "normalized_user_name", "password_hash", "security_stamp" },
                values: new object[] { "e5976f80-6d41-4c71-b264-64c3e0ba9fef", false, null, null, null });
        }
    }
}
