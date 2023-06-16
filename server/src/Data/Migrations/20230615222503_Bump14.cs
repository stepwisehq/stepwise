using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump14 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "workspaces",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "orgs",
                keyColumn: "id",
                keyValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "runbook_container_id",
                table: "workspaces",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "runbooks",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "item_container_id",
                table: "runbooks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "rank",
                table: "runbooks",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "rank_container_id",
                table: "runbooks",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "runbooks",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateTable(
                name: "rank_containers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    max = table.Column<string>(type: "text", nullable: false),
                    min = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rank_containers", x => x.id);
                });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "2dd6da11-a85f-41bf-9d4a-efa92da17613", "AQAAAAIAAYagAAAAEOSjk+cLrkyrFE5Xy4OT4aCUeRxfLjdAdykLs7bzj1Gy2c9MHjjTf08mYz7RPdeZqw==" });

            migrationBuilder.CreateIndex(
                name: "ix_workspaces_runbook_container_id",
                table: "workspaces",
                column: "runbook_container_id");

            migrationBuilder.CreateIndex(
                name: "ix_runbooks_item_container_id",
                table: "runbooks",
                column: "item_container_id");

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_rank_containers_item_container_id",
                table: "runbooks",
                column: "item_container_id",
                principalTable: "rank_containers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_workspaces_rank_containers_runbook_container_id",
                table: "workspaces",
                column: "runbook_container_id",
                principalTable: "rank_containers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_rank_containers_item_container_id",
                table: "runbooks");

            migrationBuilder.DropForeignKey(
                name: "fk_workspaces_rank_containers_runbook_container_id",
                table: "workspaces");

            migrationBuilder.DropTable(
                name: "rank_containers");

            migrationBuilder.DropIndex(
                name: "ix_workspaces_runbook_container_id",
                table: "workspaces");

            migrationBuilder.DropIndex(
                name: "ix_runbooks_item_container_id",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "runbook_container_id",
                table: "workspaces");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "item_container_id",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "rank",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "rank_container_id",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "runbooks");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "89ff3cf0-9025-4ef0-a248-f192d1c1803b", "AQAAAAIAAYagAAAAEAsDY7ij/Uew5rcw5WqDvQTbuG3Wev5s1//5WQaSw5vUxqdhb/kVyp4B8yWInOKspQ==" });

            migrationBuilder.InsertData(
                table: "orgs",
                columns: new[] { "id", "email_domain", "key", "name" },
                values: new object[] { 1, "stepwise.dev", "stepwise", "StepWise" });

            migrationBuilder.InsertData(
                table: "workspaces",
                columns: new[] { "id", "name", "org_id" },
                values: new object[] { 1, "Default", 1 });
        }
    }
}
