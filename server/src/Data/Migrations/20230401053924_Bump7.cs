using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump7 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "doc_attachments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    docid = table.Column<int>(name: "doc_id", type: "integer", nullable: false),
                    orgid = table.Column<int>(name: "org_id", type: "integer", nullable: false),
                    userid = table.Column<Guid>(name: "user_id", type: "uuid", nullable: false),
                    fileid = table.Column<Guid>(name: "file_id", type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_doc_attachments", x => x.id);
                    table.ForeignKey(
                        name: "fk_doc_attachments_docs_doc_id",
                        column: x => x.docid,
                        principalTable: "docs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_doc_attachments_files_file_id",
                        column: x => x.fileid,
                        principalTable: "files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_doc_attachments_orgs_org_id",
                        column: x => x.orgid,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_doc_attachments_users_user_id",
                        column: x => x.userid,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "2edafe17-3f8b-4d74-b97f-3878584e54ea", "AQAAAAIAAYagAAAAEL2WesXLIy9aAMk0LcMZl+let/r/wJk68Rn6bP3tF1NZeB+pO2wvJR5jovGWfz+O8g==" });

            migrationBuilder.CreateIndex(
                name: "ix_doc_attachments_doc_id",
                table: "doc_attachments",
                column: "doc_id");

            migrationBuilder.CreateIndex(
                name: "ix_doc_attachments_file_id",
                table: "doc_attachments",
                column: "file_id");

            migrationBuilder.CreateIndex(
                name: "ix_doc_attachments_org_id",
                table: "doc_attachments",
                column: "org_id");

            migrationBuilder.CreateIndex(
                name: "ix_doc_attachments_user_id",
                table: "doc_attachments",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "doc_attachments");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "1265b4ff-3acc-40d2-bdeb-d37745369de9", "AQAAAAIAAYagAAAAEJswj5jcSZ4VrwR23Zvoo1jB7kNdQltPaIjVSsWwlwN/6UTIDjYoMNskAXQPmAIJwA==" });
        }
    }
}
