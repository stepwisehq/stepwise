using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_workflow_executions_execution_states_current_step_id1",
                table: "workflow_executions");

            migrationBuilder.DropIndex(
                name: "ix_workflow_executions_current_step_id",
                table: "workflow_executions");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_workflow_executions_current_step_id",
                table: "workflow_executions",
                column: "current_step_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_workflow_executions_execution_states_current_step_id1",
                table: "workflow_executions",
                column: "current_step_id",
                principalTable: "workflow_execution_steps",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
