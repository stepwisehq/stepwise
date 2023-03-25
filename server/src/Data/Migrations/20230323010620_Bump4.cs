using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "companies");

            migrationBuilder.AddColumn<Guid>(
                name: "user_id",
                table: "runbooks",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "user_id",
                table: "docs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "user_id",
                table: "doc_commits",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "d574449d-cb66-4701-94e4-8b12a3d78793", "AQAAAAIAAYagAAAAEKAtE0PyJHhdBWGw7t1nRZwl3uwrWWu78Tj99PsbEVMbZmhnO+NjXR5rxf0Hd7I0DA==" });

            migrationBuilder.CreateIndex(
                name: "ix_runbooks_user_id",
                table: "runbooks",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_docs_user_id",
                table: "docs",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_doc_commits_user_id",
                table: "doc_commits",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_doc_commits_users_user_id",
                table: "doc_commits",
                column: "user_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_docs_asp_net_users_user_id",
                table: "docs",
                column: "user_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_users_user_id",
                table: "runbooks",
                column: "user_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_doc_commits_users_user_id",
                table: "doc_commits");

            migrationBuilder.DropForeignKey(
                name: "fk_docs_asp_net_users_user_id",
                table: "docs");

            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_users_user_id",
                table: "runbooks");

            migrationBuilder.DropIndex(
                name: "ix_runbooks_user_id",
                table: "runbooks");

            migrationBuilder.DropIndex(
                name: "ix_docs_user_id",
                table: "docs");

            migrationBuilder.DropIndex(
                name: "ix_doc_commits_user_id",
                table: "doc_commits");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "docs");

            migrationBuilder.DropColumn(
                name: "user_id",
                table: "doc_commits");

            migrationBuilder.CreateTable(
                name: "companies",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_companies", x => x.id);
                });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "3a34cdcb-2d67-46e8-9b69-e79adf836e5f", "AQAAAAIAAYagAAAAEDKePvcWYN4RzgAWOUWkqozz7ucIw4g1xnakiYa7rd066gSE2eV9sHBg55mZ7XqPKQ==" });
        }
    }
}
