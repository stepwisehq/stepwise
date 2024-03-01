using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameExecutionsToRun : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_execution_steps_step_id",
                table: "attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_attachments_executions_execution_id",
                table: "attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_executions_executions_execution_id",
                table: "runbook_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_execution_data_executions_execution_id",
                table: "wf_data");

            migrationBuilder.DropForeignKey(
                name: "fk_executions_users_author_id",
                table: "wf_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_executions_workflow_revisions_workflow_temp_id",
                table: "wf_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_execution_inputs_execution_steps_step_id",
                table: "wf_inputs");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_steps_wf_executions_execution_id",
                table: "wf_steps");

            migrationBuilder.DropPrimaryKey(
                name: "pk_execution_steps",
                table: "wf_steps");

            migrationBuilder.DropPrimaryKey(
                name: "pk_execution_inputs",
                table: "wf_inputs");

            migrationBuilder.DropPrimaryKey(
                name: "pk_executions",
                table: "wf_executions");

            migrationBuilder.DropPrimaryKey(
                name: "pk_execution_data",
                table: "wf_data");

            migrationBuilder.RenameColumn(
                name: "execution_id",
                table: "wf_steps",
                newName: "run_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_steps_execution_id_key",
                table: "wf_steps",
                newName: "ix_wf_steps_run_id_key");

            migrationBuilder.RenameIndex(
                name: "ix_executions_author_id",
                table: "wf_executions",
                newName: "ix_run_author_id");

            migrationBuilder.RenameColumn(
                name: "execution_id",
                table: "wf_data",
                newName: "run_id");

            migrationBuilder.RenameIndex(
                name: "ix_execution_data_execution_id",
                table: "wf_data",
                newName: "ix_run_data_run_id");

            migrationBuilder.RenameColumn(
                name: "execution_id",
                table: "attachments",
                newName: "run_id");

            migrationBuilder.RenameIndex(
                name: "ix_attachments_execution_id_step_id_file_id",
                table: "attachments",
                newName: "ix_attachments_run_id_step_id_file_id");

            migrationBuilder.Sql("ALTER TYPE execution_status RENAME TO run_status");

            migrationBuilder.AlterColumn<string>(
                name: "discriminator",
                table: "attachments",
                type: "character varying(13)",
                maxLength: 13,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(21)",
                oldMaxLength: 21);

            migrationBuilder.AddPrimaryKey(
                name: "pk_run_steps",
                table: "wf_steps",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_run_inputs",
                table: "wf_inputs",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_run",
                table: "wf_executions",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_run_data",
                table: "wf_data",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_run_run_id",
                table: "attachments",
                column: "run_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_run_steps_step_id",
                table: "attachments",
                column: "step_id",
                principalTable: "wf_steps",
                principalColumn: "id");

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
                name: "fk_run_inputs_run_steps_step_id",
                table: "wf_inputs",
                column: "step_id",
                principalTable: "wf_steps",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_wf_steps_wf_executions_run_id",
                table: "wf_steps",
                column: "run_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_run_run_id",
                table: "attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_attachments_run_steps_step_id",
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
                name: "fk_run_inputs_run_steps_step_id",
                table: "wf_inputs");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_steps_wf_executions_run_id",
                table: "wf_steps");

            migrationBuilder.DropPrimaryKey(
                name: "pk_run_steps",
                table: "wf_steps");

            migrationBuilder.DropPrimaryKey(
                name: "pk_run_inputs",
                table: "wf_inputs");

            migrationBuilder.DropPrimaryKey(
                name: "pk_run",
                table: "wf_executions");

            migrationBuilder.DropPrimaryKey(
                name: "pk_run_data",
                table: "wf_data");

            migrationBuilder.RenameColumn(
                name: "run_id",
                table: "wf_steps",
                newName: "execution_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_steps_run_id_key",
                table: "wf_steps",
                newName: "ix_wf_steps_execution_id_key");

            migrationBuilder.RenameIndex(
                name: "ix_run_author_id",
                table: "wf_executions",
                newName: "ix_executions_author_id");

            migrationBuilder.RenameColumn(
                name: "run_id",
                table: "wf_data",
                newName: "execution_id");

            migrationBuilder.RenameIndex(
                name: "ix_run_data_run_id",
                table: "wf_data",
                newName: "ix_execution_data_execution_id");

            migrationBuilder.RenameColumn(
                name: "run_id",
                table: "attachments",
                newName: "execution_id");

            migrationBuilder.RenameIndex(
                name: "ix_attachments_run_id_step_id_file_id",
                table: "attachments",
                newName: "ix_attachments_execution_id_step_id_file_id");

            migrationBuilder.Sql("ALTER TYPE run_status RENAME TO execution_status");

            migrationBuilder.AlterColumn<string>(
                name: "discriminator",
                table: "attachments",
                type: "character varying(21)",
                maxLength: 21,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(13)",
                oldMaxLength: 13);

            migrationBuilder.AddPrimaryKey(
                name: "pk_execution_steps",
                table: "wf_steps",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_execution_inputs",
                table: "wf_inputs",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_executions",
                table: "wf_executions",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_execution_data",
                table: "wf_data",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_execution_steps_step_id",
                table: "attachments",
                column: "step_id",
                principalTable: "wf_steps",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_executions_execution_id",
                table: "attachments",
                column: "execution_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_executions_executions_execution_id",
                table: "runbook_executions",
                column: "execution_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_execution_data_executions_execution_id",
                table: "wf_data",
                column: "execution_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_executions_users_author_id",
                table: "wf_executions",
                column: "author_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_executions_workflow_revisions_workflow_temp_id",
                table: "wf_executions",
                columns: new[] { "workflow_id", "workflow_revision" },
                principalTable: "wf_revisions",
                principalColumns: new[] { "workflow_id", "revision" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_execution_inputs_execution_steps_step_id",
                table: "wf_inputs",
                column: "step_id",
                principalTable: "wf_steps",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_wf_steps_wf_executions_execution_id",
                table: "wf_steps",
                column: "execution_id",
                principalTable: "wf_executions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
