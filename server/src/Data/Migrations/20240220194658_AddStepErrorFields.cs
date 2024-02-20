using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStepErrorFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "error",
                table: "wf_steps",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "error_cause",
                table: "wf_steps",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "error",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "error_cause",
                table: "wf_steps");
        }
    }
}
