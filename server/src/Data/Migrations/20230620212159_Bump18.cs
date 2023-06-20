using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump18 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "doc_snapshots",
                columns: table => new
                {
                    doc_id = table.Column<int>(type: "integer", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false),
                    doc_json = table.Column<JsonElement>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_doc_snapshots", x => new { x.doc_id, x.version });
                });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "29bd8035-45c0-430e-a538-4aa1b02eac0c", "AQAAAAIAAYagAAAAEIdyAzD+lqGSWa0BkzkXcgNZR3HNFwIC36hJ/3SNS4wbrxdm1dQgDmYxGRMnPfaDAQ==" });

            migrationBuilder.CreateIndex(
                name: "ix_runbooks_rank",
                table: "runbooks",
                column: "rank");

            migrationBuilder.CreateIndex(
                name: "ix_doc_snapshots_doc_id_is_published_version",
                table: "doc_snapshots",
                columns: new[] { "doc_id", "is_published", "version" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "doc_snapshots");

            migrationBuilder.DropIndex(
                name: "ix_runbooks_rank",
                table: "runbooks");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "8c0db735-dcdc-4c01-a084-3fa2550e8fa8", "AQAAAAIAAYagAAAAEDvCl/xOKkOPeZ6nMupw0/EezTqfJkG58LOb6F2WNEdqPH+jPtLA4YtIwDVMAQrmGQ==" });
        }
    }
}
