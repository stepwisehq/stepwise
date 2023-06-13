using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump11 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "email_domain",
                table: "orgs",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "881e13da-b0a8-4c59-bb25-27c53306964a", "AQAAAAIAAYagAAAAEFyOVExewcIMZtruIRQT+FlUi5d7LWLJHNkudnZRLbPGLf18njsS+wuzRicT6e/3Rw==" });

            migrationBuilder.UpdateData(
                table: "orgs",
                keyColumn: "id",
                keyValue: 1,
                column: "email_domain",
                value: "stepwise.dev");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "email_domain",
                table: "orgs");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "87a3eb9c-58b7-4e55-80c3-66b23c6b26d5", "AQAAAAIAAYagAAAAEOG4+zMm+TOcI/j3ttarIVkU6kLubP5DbR8cQ0Pa+KTKRHEVkDGddk/QEqtlBi1zOQ==" });
        }
    }
}
