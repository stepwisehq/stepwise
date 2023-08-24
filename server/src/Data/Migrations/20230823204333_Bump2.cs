using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "runbook_executions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    runbook_id = table.Column<int>(type: "integer", nullable: false),
                    doc_id = table.Column<Guid>(type: "uuid", nullable: false),
                    doc_version = table.Column<int>(type: "integer", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_runbook_executions", x => x.id);
                    table.ForeignKey(
                        name: "fk_runbook_executions_doc_snapshots_doc_id_doc_version",
                        columns: x => new { x.doc_id, x.doc_version },
                        principalTable: "doc_snapshots",
                        principalColumns: new[] { "doc_id", "version" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_runbook_executions_executions_execution_id",
                        column: x => x.execution_id,
                        principalTable: "workflow_executions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_runbook_executions_runbooks_runbook_id",
                        column: x => x.runbook_id,
                        principalTable: "runbooks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_runbook_executions_doc_id_doc_version",
                table: "runbook_executions",
                columns: new[] { "doc_id", "doc_version" });

            migrationBuilder.CreateIndex(
                name: "ix_runbook_executions_execution_id",
                table: "runbook_executions",
                column: "execution_id");

            migrationBuilder.CreateIndex(
                name: "ix_runbook_executions_runbook_id",
                table: "runbook_executions",
                column: "runbook_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "runbook_executions");
        }
    }
}
