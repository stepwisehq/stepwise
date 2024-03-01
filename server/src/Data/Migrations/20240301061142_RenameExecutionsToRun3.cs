using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameExecutionsToRun3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_runbook_executions_doc_snapshots_doc_id_doc_version",
                table: "runbook_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_executions_orgs_org_id",
                table: "runbook_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_executions_runbooks_runbook_id",
                table: "runbook_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_executions_runs_run_id",
                table: "runbook_executions");

            migrationBuilder.DropPrimaryKey(
                name: "pk_runbook_executions",
                table: "runbook_executions");

            migrationBuilder.RenameTable(
                name: "runbook_executions",
                newName: "runbook_runs");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_executions_runbook_id",
                table: "runbook_runs",
                newName: "ix_runbook_runs_runbook_id");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_executions_run_id",
                table: "runbook_runs",
                newName: "ix_runbook_runs_run_id");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_executions_org_id",
                table: "runbook_runs",
                newName: "ix_runbook_runs_org_id");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_executions_doc_id_doc_version",
                table: "runbook_runs",
                newName: "ix_runbook_runs_doc_id_doc_version");

            migrationBuilder.AddPrimaryKey(
                name: "pk_runbook_runs",
                table: "runbook_runs",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_runs_doc_snapshots_doc_id_doc_version",
                table: "runbook_runs",
                columns: new[] { "doc_id", "doc_version" },
                principalTable: "doc_snapshots",
                principalColumns: new[] { "doc_id", "version" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_runs_orgs_org_id",
                table: "runbook_runs",
                column: "org_id",
                principalTable: "orgs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_runs_runbooks_runbook_id",
                table: "runbook_runs",
                column: "runbook_id",
                principalTable: "runbooks",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_runs_runs_run_id",
                table: "runbook_runs",
                column: "run_id",
                principalTable: "wf_runs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_runbook_runs_doc_snapshots_doc_id_doc_version",
                table: "runbook_runs");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_runs_orgs_org_id",
                table: "runbook_runs");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_runs_runbooks_runbook_id",
                table: "runbook_runs");

            migrationBuilder.DropForeignKey(
                name: "fk_runbook_runs_runs_run_id",
                table: "runbook_runs");

            migrationBuilder.DropPrimaryKey(
                name: "pk_runbook_runs",
                table: "runbook_runs");

            migrationBuilder.RenameTable(
                name: "runbook_runs",
                newName: "runbook_executions");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_runs_runbook_id",
                table: "runbook_executions",
                newName: "ix_runbook_executions_runbook_id");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_runs_run_id",
                table: "runbook_executions",
                newName: "ix_runbook_executions_run_id");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_runs_org_id",
                table: "runbook_executions",
                newName: "ix_runbook_executions_org_id");

            migrationBuilder.RenameIndex(
                name: "ix_runbook_runs_doc_id_doc_version",
                table: "runbook_executions",
                newName: "ix_runbook_executions_doc_id_doc_version");

            migrationBuilder.AddPrimaryKey(
                name: "pk_runbook_executions",
                table: "runbook_executions",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_executions_doc_snapshots_doc_id_doc_version",
                table: "runbook_executions",
                columns: new[] { "doc_id", "doc_version" },
                principalTable: "doc_snapshots",
                principalColumns: new[] { "doc_id", "version" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_executions_orgs_org_id",
                table: "runbook_executions",
                column: "org_id",
                principalTable: "orgs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_executions_runbooks_runbook_id",
                table: "runbook_executions",
                column: "runbook_id",
                principalTable: "runbooks",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_runbook_executions_runs_run_id",
                table: "runbook_executions",
                column: "run_id",
                principalTable: "wf_runs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
