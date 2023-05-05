using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump9 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "finished_at",
                table: "workflow_executions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "started_at",
                table: "workflow_executions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "finished_at",
                table: "workflow_execution_states",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "started_at",
                table: "workflow_execution_states",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "faeed5c3-57f6-4896-a70f-7372e0de93b0", "AQAAAAIAAYagAAAAEPsKKmdw//R4mIcDEQ5HX9aIJV5M0Vk3NhXufBNv6YiTktAbPp4iegmaSmEr88Zt0Q==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "finished_at",
                table: "workflow_executions");

            migrationBuilder.DropColumn(
                name: "started_at",
                table: "workflow_executions");

            migrationBuilder.DropColumn(
                name: "finished_at",
                table: "workflow_execution_states");

            migrationBuilder.DropColumn(
                name: "started_at",
                table: "workflow_execution_states");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "c95641ac-af67-48ae-9c67-d6502c01a811", "AQAAAAIAAYagAAAAEJxdaJHTlJvbutlomf5EE65ICyxSgf74AZx7ZVESoCP7pSfvuf9YywFyhksP57ucFA==" });
        }
    }
}
