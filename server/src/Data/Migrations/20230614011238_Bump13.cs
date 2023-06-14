using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump13 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "key",
                table: "orgs",
                type: "citext",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "89ff3cf0-9025-4ef0-a248-f192d1c1803b", "AQAAAAIAAYagAAAAEAsDY7ij/Uew5rcw5WqDvQTbuG3Wev5s1//5WQaSw5vUxqdhb/kVyp4B8yWInOKspQ==" });

            migrationBuilder.UpdateData(
                table: "orgs",
                keyColumn: "id",
                keyValue: 1,
                column: "key",
                value: "stepwise");

            migrationBuilder.CreateIndex(
                name: "ix_orgs_key",
                table: "orgs",
                column: "key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_orgs_key",
                table: "orgs");

            migrationBuilder.DropColumn(
                name: "key",
                table: "orgs");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "2b5dd3ef-75d3-4665-8bbb-9b7f59d6c1b3", "AQAAAAIAAYagAAAAEP+hGAyLP/ABUXoUPF1lzy8thDpic/o+OAyLI+KpNjR0QrS6mRRjak0TVmukEfS0PQ==" });
        }
    }
}
