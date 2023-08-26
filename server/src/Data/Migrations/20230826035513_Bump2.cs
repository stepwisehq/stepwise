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
            migrationBuilder.DropForeignKey(
                name: "fk_break_point_execution_states_execution_step_id",
                table: "workflow_breakpoints");

            migrationBuilder.DropForeignKey(
                name: "fk_execution_responses_execution_states_execution_step_id",
                table: "workflow_execution_prompts");

            migrationBuilder.DropPrimaryKey(
                name: "pk_execution_states",
                table: "workflow_execution_steps");

            migrationBuilder.AddPrimaryKey(
                name: "pk_execution_steps",
                table: "workflow_execution_steps",
                column: "id");

            migrationBuilder.CreateTable(
                name: "execution_attachments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step_id = table.Column<Guid>(type: "uuid", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_execution_attachments", x => x.id);
                    table.ForeignKey(
                        name: "fk_execution_attachments_execution_steps_step_id",
                        column: x => x.step_id,
                        principalTable: "workflow_execution_steps",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_execution_attachments_executions_execution_id",
                        column: x => x.execution_id,
                        principalTable: "workflow_executions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_execution_attachments_files_file_id",
                        column: x => x.file_id,
                        principalTable: "files",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_execution_attachments_orgs_org_id",
                        column: x => x.org_id,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_execution_attachments_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_execution_attachments_execution_id",
                table: "execution_attachments",
                column: "execution_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_attachments_file_id",
                table: "execution_attachments",
                column: "file_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_attachments_org_id",
                table: "execution_attachments",
                column: "org_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_attachments_step_id",
                table: "execution_attachments",
                column: "step_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_attachments_user_id",
                table: "execution_attachments",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_break_point_execution_steps_execution_step_id",
                table: "workflow_breakpoints",
                columns: new[] { "execution_id", "execution_state_id" },
                principalTable: "workflow_execution_steps",
                principalColumns: new[] { "execution_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_execution_responses_execution_steps_execution_step_id",
                table: "workflow_execution_prompts",
                column: "execution_step_id",
                principalTable: "workflow_execution_steps",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_break_point_execution_steps_execution_step_id",
                table: "workflow_breakpoints");

            migrationBuilder.DropForeignKey(
                name: "fk_execution_responses_execution_steps_execution_step_id",
                table: "workflow_execution_prompts");

            migrationBuilder.DropTable(
                name: "execution_attachments");

            migrationBuilder.DropPrimaryKey(
                name: "pk_execution_steps",
                table: "workflow_execution_steps");

            migrationBuilder.AddPrimaryKey(
                name: "pk_execution_states",
                table: "workflow_execution_steps",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_break_point_execution_states_execution_step_id",
                table: "workflow_breakpoints",
                columns: new[] { "execution_id", "execution_state_id" },
                principalTable: "workflow_execution_steps",
                principalColumns: new[] { "execution_id", "id" });

            migrationBuilder.AddForeignKey(
                name: "fk_execution_responses_execution_states_execution_step_id",
                table: "workflow_execution_prompts",
                column: "execution_step_id",
                principalTable: "workflow_execution_steps",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
