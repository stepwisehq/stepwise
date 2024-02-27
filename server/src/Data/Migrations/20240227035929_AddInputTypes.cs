using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInputTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_wf_inputs_wf_steps_step_id",
                table: "wf_inputs");

            migrationBuilder.DropPrimaryKey(
                name: "pk_wf_inputs",
                table: "wf_inputs");

            migrationBuilder.RenameColumn(
                name: "value",
                table: "wf_inputs",
                newName: "bool_input_value");

            migrationBuilder.AddColumn<double>(
                name: "float_input_value",
                table: "wf_inputs",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "int_input_value",
                table: "wf_inputs",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "string_input_value",
                table: "wf_inputs",
                type: "text",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "pk_execution_inputs",
                table: "wf_inputs",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_execution_inputs_execution_steps_step_id",
                table: "wf_inputs",
                column: "step_id",
                principalTable: "wf_steps",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_execution_inputs_execution_steps_step_id",
                table: "wf_inputs");

            migrationBuilder.DropPrimaryKey(
                name: "pk_execution_inputs",
                table: "wf_inputs");

            migrationBuilder.DropColumn(
                name: "float_input_value",
                table: "wf_inputs");

            migrationBuilder.DropColumn(
                name: "int_input_value",
                table: "wf_inputs");

            migrationBuilder.DropColumn(
                name: "string_input_value",
                table: "wf_inputs");

            migrationBuilder.RenameColumn(
                name: "bool_input_value",
                table: "wf_inputs",
                newName: "value");

            migrationBuilder.AddPrimaryKey(
                name: "pk_wf_inputs",
                table: "wf_inputs",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_inputs_wf_steps_step_id",
                table: "wf_inputs",
                column: "step_id",
                principalTable: "wf_steps",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
