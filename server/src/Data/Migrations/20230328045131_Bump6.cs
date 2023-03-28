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
                    content = table.Column<byte[]>(type: "bytea", nullable: true),
                    largeobject = table.Column<uint>(name: "large_object", type: "oid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_files", x => x.id);
                });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "a6efb8f2-4126-4ab9-9a08-35c45e1dd259", "AQAAAAIAAYagAAAAECp0dlAYIQekwFlvY148AZFutEL4nhPOYNKSN7IQH7EPuaO3eMhr53WDmj7dwEDdBw==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
