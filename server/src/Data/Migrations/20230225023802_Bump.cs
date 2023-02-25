using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_doc_commits_doc_doc_id",
                table: "doc_commits");

            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_doc_doc_id",
                table: "runbooks");

            migrationBuilder.DropPrimaryKey(
                name: "pk_doc",
                table: "doc");

            migrationBuilder.RenameTable(
                name: "doc",
                newName: "docs");

            migrationBuilder.AddPrimaryKey(
                name: "pk_docs",
                table: "docs",
                column: "id");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                column: "concurrency_stamp",
                value: "07e8d39c-1267-4d20-9ef4-4469366f6a66");

            migrationBuilder.AddForeignKey(
                name: "fk_doc_commits_docs_doc_id",
                table: "doc_commits",
                column: "doc_id",
                principalTable: "docs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_docs_doc_id",
                table: "runbooks",
                column: "doc_id",
                principalTable: "docs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_doc_commits_docs_doc_id",
                table: "doc_commits");

            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_docs_doc_id",
                table: "runbooks");

            migrationBuilder.DropPrimaryKey(
                name: "pk_docs",
                table: "docs");

            migrationBuilder.RenameTable(
                name: "docs",
                newName: "doc");

            migrationBuilder.AddPrimaryKey(
                name: "pk_doc",
                table: "doc",
                column: "id");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                column: "concurrency_stamp",
                value: "28a65f49-6bd7-4ca5-9997-85b0c7a076f8");

            migrationBuilder.AddForeignKey(
                name: "fk_doc_commits_doc_doc_id",
                table: "doc_commits",
                column: "doc_id",
                principalTable: "doc",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_doc_doc_id",
                table: "runbooks",
                column: "doc_id",
                principalTable: "doc",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
