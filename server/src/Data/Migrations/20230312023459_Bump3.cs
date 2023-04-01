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

            migrationBuilder.AddColumn<int>(
                name: "org_id",
                table: "asp_net_users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "asp_net_user_tokens",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "login_provider",
                table: "asp_net_user_tokens",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "provider_key",
                table: "asp_net_user_logins",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "login_provider",
                table: "asp_net_user_logins",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(128)",
                oldMaxLength: 128);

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
                columns: new[] { "concurrency_stamp", "email_confirmed", "normalized_user_name", "org_id", "password_hash", "phone_number", "security_stamp", "user_name" },
                values: new object[] { "3a34cdcb-2d67-46e8-9b69-e79adf836e5f", true, "ADMIN@GMAIL.COM", 1, "AQAAAAIAAYagAAAAEDKePvcWYN4RzgAWOUWkqozz7ucIw4g1xnakiYa7rd066gSE2eV9sHBg55mZ7XqPKQ==", null, "b74ddd14-6340-4840-95c2-db12554843e5", "admin@gmail.com" });

            migrationBuilder.InsertData(
                table: "orgs",
                columns: new[] { "id", "name" },
                values: new object[] { 1, "StepWise" });

            migrationBuilder.InsertData(
                table: "workspaces",
                columns: new[] { "id", "name", "org_id" },
                values: new object[] { 1, "Default", 1 });

            migrationBuilder.CreateIndex(
                name: "ix_runbooks_org_id",
                table: "runbooks",
                column: "org_id");

            migrationBuilder.CreateIndex(
                name: "ix_runbooks_workspace_id",
                table: "runbooks",
                column: "workspace_id");

            migrationBuilder.CreateIndex(
                name: "ix_asp_net_users_org_id",
                table: "asp_net_users",
                column: "org_id");

            migrationBuilder.CreateIndex(
                name: "ix_workspaces_org_id",
                table: "workspaces",
                column: "org_id");

            migrationBuilder.AddForeignKey(
                name: "fk_asp_net_users_orgs_org_id",
                table: "asp_net_users",
                column: "org_id",
                principalTable: "orgs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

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
                name: "fk_asp_net_users_orgs_org_id",
                table: "asp_net_users");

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

            migrationBuilder.DropIndex(
                name: "ix_asp_net_users_org_id",
                table: "asp_net_users");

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

            migrationBuilder.DropColumn(
                name: "org_id",
                table: "asp_net_users");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "asp_net_user_tokens",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "login_provider",
                table: "asp_net_user_tokens",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "provider_key",
                table: "asp_net_user_logins",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "login_provider",
                table: "asp_net_user_logins",
                type: "character varying(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "email_confirmed", "normalized_user_name", "password_hash", "phone_number", "security_stamp", "user_name" },
                values: new object[] { "e5976f80-6d41-4c71-b264-64c3e0ba9fef", false, null, null, "1234567890", null, "admin" });
        }
    }
}
