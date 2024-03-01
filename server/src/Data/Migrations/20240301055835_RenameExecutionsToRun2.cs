using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameExecutionsToRun2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_run_run_id",
                table: "attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_executions_run_execution_id",
                table: "runbook_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_run_data_run_run_id",
                table: "wf_data");

            migrationBuilder.DropForeignKey(
                name: "fk_run_users_author_id",
                table: "wf_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_run_workflow_revisions_workflow_temp_id",
                table: "wf_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_steps_wf_executions_run_id",
                table: "wf_steps");

            migrationBuilder.DropPrimaryKey(
                name: "pk_run",
                table: "wf_executions");

            migrationBuilder.RenameTable(
                name: "wf_executions",
                newName: "wf_runs");

            migrationBuilder.RenameColumn(
                name: "execution_id",
                table: "runbook_executions",
                newName: "run_id");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_executions_execution_id",
                table: "runbook_executions",
                newName: "ix_runbook_executions_run_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_executions_workflow_id_workflow_revision",
                table: "wf_runs",
                newName: "ix_wf_runs_workflow_id_workflow_revision");

            migrationBuilder.RenameIndex(
                name: "ix_run_author_id",
                table: "wf_runs",
                newName: "ix_runs_author_id");

            migrationBuilder.AlterColumn<JsonElement>(
                name: "data",
                table: "wf_data",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(JsonElement),
                oldType: "json");

            migrationBuilder.AddPrimaryKey(
                name: "pk_runs",
                table: "wf_runs",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_runs_run_id",
                table: "attachments",
                column: "run_id",
                principalTable: "wf_runs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_executions_runs_run_id",
                table: "runbook_executions",
                column: "run_id",
                principalTable: "wf_runs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_run_data_runs_run_id",
                table: "wf_data",
                column: "run_id",
                principalTable: "wf_runs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runs_users_author_id",
                table: "wf_runs",
                column: "author_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runs_workflow_revisions_workflow_temp_id",
                table: "wf_runs",
                columns: new[] { "workflow_id", "workflow_revision" },
                principalTable: "wf_revisions",
                principalColumns: new[] { "workflow_id", "revision" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_wf_steps_wf_runs_run_id",
                table: "wf_steps",
                column: "run_id",
                principalTable: "wf_runs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_runs_run_id",
                table: "attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_executions_runs_run_id",
                table: "runbook_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_run_data_runs_run_id",
                table: "wf_data");

            migrationBuilder.DropForeignKey(
                name: "fk_runs_users_author_id",
                table: "wf_runs");

            migrationBuilder.DropForeignKey(
                name: "fk_runs_workflow_revisions_workflow_temp_id",
                table: "wf_runs");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_steps_wf_runs_run_id",
                table: "wf_steps");

            migrationBuilder.DropPrimaryKey(
                name: "pk_runs",
                table: "wf_runs");

            migrationBuilder.RenameTable(
                name: "wf_runs",
                newName: "wf_executions");

            migrationBuilder.RenameColumn(
                name: "run_id",
                table: "runbook_executions",
                newName: "execution_id");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_executions_run_id",
                table: "runbook_executions",
                newName: "ix_runbook_executions_execution_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_runs_workflow_id_workflow_revision",
                table: "wf_executions",
                newName: "ix_wf_executions_workflow_id_workflow_revision");

            migrationBuilder.RenameIndex(
                name: "ix_runs_author_id",
                table: "wf_executions",
                newName: "ix_run_author_id");

            migrationBuilder.AlterColumn<JsonElement>(
                name: "data",
                table: "wf_data",
                type: "json",
                nullable: false,
                oldClrType: typeof(JsonElement),
                oldType: "jsonb");

            migrationBuilder.AddPrimaryKey(
                name: "pk_run",
                table: "wf_executions",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_run_run_id",
                table: "attachments",
                column: "run_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_executions_run_execution_id",
                table: "runbook_executions",
                column: "execution_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_run_data_run_run_id",
                table: "wf_data",
                column: "run_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_run_users_author_id",
                table: "wf_executions",
                column: "author_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_run_workflow_revisions_workflow_temp_id",
                table: "wf_executions",
                columns: new[] { "workflow_id", "workflow_revision" },
                principalTable: "wf_revisions",
                principalColumns: new[] { "workflow_id", "revision" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_wf_steps_wf_executions_run_id",
                table: "wf_steps",
                column: "run_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
