using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "reference",
                table: "doc_commits",
                newName: "ref");

            migrationBuilder.RenameIndex(
                name: "ix_doc_commits_reference",
                table: "doc_commits",
                newName: "ix_doc_commits_ref");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                column: "concurrency_stamp",
                value: "e5976f80-6d41-4c71-b264-64c3e0ba9fef");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ref",
                table: "doc_commits",
                newName: "reference");

            migrationBuilder.RenameIndex(
                name: "ix_doc_commits_ref",
                table: "doc_commits",
                newName: "ix_doc_commits_reference");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                column: "concurrency_stamp",
                value: "07e8d39c-1267-4d20-9ef4-4469366f6a66");
        }
    }
}
