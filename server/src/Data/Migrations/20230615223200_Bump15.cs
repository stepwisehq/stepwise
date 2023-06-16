using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump15 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_rank_containers_item_container_id",
                table: "runbooks");

            migrationBuilder.DropForeignKey(
                name: "fk_workspaces_rank_containers_runbook_container_id",
                table: "workspaces");

            migrationBuilder.DropPrimaryKey(
                name: "pk_rank_containers",
                table: "rank_containers");

            migrationBuilder.RenameTable(
                name: "rank_containers",
                newName: "item_containers");

            migrationBuilder.AddPrimaryKey(
                name: "pk_item_containers",
                table: "item_containers",
                column: "id");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "3b0bd102-2bc8-4dec-a579-d9842a419e93", "AQAAAAIAAYagAAAAEAtJn9d2QsNU8i6kPAm9PP5YT8FTTdACeQbu9Udi9HZGsjlAK5BViLSS1y+1mpVy+g==" });

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_item_containers_item_container_id",
                table: "runbooks",
                column: "item_container_id",
                principalTable: "item_containers",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_workspaces_item_containers_runbook_container_id",
                table: "workspaces",
                column: "runbook_container_id",
                principalTable: "item_containers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_item_containers_item_container_id",
                table: "runbooks");

            migrationBuilder.DropForeignKey(
                name: "fk_workspaces_item_containers_runbook_container_id",
                table: "workspaces");

            migrationBuilder.DropPrimaryKey(
                name: "pk_item_containers",
                table: "item_containers");

            migrationBuilder.RenameTable(
                name: "item_containers",
                newName: "rank_containers");

            migrationBuilder.AddPrimaryKey(
                name: "pk_rank_containers",
                table: "rank_containers",
                column: "id");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "2dd6da11-a85f-41bf-9d4a-efa92da17613", "AQAAAAIAAYagAAAAEOSjk+cLrkyrFE5Xy4OT4aCUeRxfLjdAdykLs7bzj1Gy2c9MHjjTf08mYz7RPdeZqw==" });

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
    }
}
