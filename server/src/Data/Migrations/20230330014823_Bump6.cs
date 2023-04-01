using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump6 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "files",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    orgid = table.Column<int>(name: "org_id", type: "integer", nullable: false),
                    mediatype = table.Column<string>(name: "media_type", type: "text", nullable: false),
                    filename = table.Column<string>(name: "file_name", type: "text", nullable: true),
                    content = table.Column<byte[]>(type: "bytea", nullable: true),
                    length = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_files", x => x.id);
                    table.ForeignKey(
                        name: "fk_files_orgs_org_id",
                        column: x => x.orgid,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "large_objects",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    loid = table.Column<uint>(type: "oid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_large_objects", x => x.id);
                    table.ForeignKey(
                        name: "fk_large_objects_files_id",
                        column: x => x.id,
                        principalTable: "files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "1265b4ff-3acc-40d2-bdeb-d37745369de9", "AQAAAAIAAYagAAAAEJswj5jcSZ4VrwR23Zvoo1jB7kNdQltPaIjVSsWwlwN/6UTIDjYoMNskAXQPmAIJwA==" });

            migrationBuilder.CreateIndex(
                name: "ix_files_org_id",
                table: "files",
                column: "org_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "large_objects");

            migrationBuilder.DropTable(
                name: "files");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "d9138894-63a0-4f40-bea8-8952034fc704", "AQAAAAIAAYagAAAAEMHAkFO1jlmScqESDhlxYEMKfS8QlumPkmGPQ0Ll21YWGBbMn1nQl8zYKUiVjZPR6Q==" });
        }
    }
}
