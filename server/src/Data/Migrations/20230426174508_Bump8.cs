using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using StepWise.Server.Orchestration;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump8 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_state_status", "pending,running,succeeded,failed")
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval");

            migrationBuilder.CreateSequence(
                name: "EntityFrameworkHiLoSequence",
                incrementBy: 10);

            migrationBuilder.AddColumn<Guid>(
                name: "workflow_id",
                table: "runbooks",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "workflow_revision",
                table: "runbooks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "workflows",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    revision = table.Column<int>(type: "integer", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: true),
                    definition = table.Column<string>(type: "json", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_workflows", x => new { x.id, x.revision });
                    table.ForeignKey(
                        name: "fk_workflows_orgs_org_id",
                        column: x => x.org_id,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "workflow_executions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<ExecutionStatus>(type: "execution_status", nullable: false),
                    workflow_id = table.Column<Guid>(type: "uuid", nullable: false),
                    workflow_revision = table.Column<int>(type: "integer", nullable: false),
                    current_state = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_executions", x => x.id);
                    table.ForeignKey(
                        name: "fk_executions_workflows_workflow_id",
                        columns: x => new { x.workflow_id, x.workflow_revision },
                        principalTable: "workflows",
                        principalColumns: new[] { "id", "revision" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "workflow_execution_states",
                columns: table => new
                {
                    id = table.Column<short>(type: "smallint", nullable: false),
                    execution_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<ExecutionStateStatus>(type: "execution_state_status", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_workflow_execution_states", x => new { x.id, x.execution_id });
                    table.UniqueConstraint("ak_workflow_execution_states_execution_id_id", x => new { x.execution_id, x.id });
                    table.ForeignKey(
                        name: "fk_execution_states_executions_execution_id",
                        column: x => x.execution_id,
                        principalTable: "workflow_executions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "workflow_breakpoints",
                columns: table => new
                {
                    state = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<ExecutionStateStatus>(type: "execution_state_status", nullable: false),
                    execution_id = table.Column<long>(type: "bigint", nullable: false),
                    execution_state_id = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_workflow_breakpoints", x => new { x.execution_id, x.state, x.status });
                    table.ForeignKey(
                        name: "fk_break_point_execution_states_execution_state_id",
                        columns: x => new { x.execution_id, x.execution_state_id },
                        principalTable: "workflow_execution_states",
                        principalColumns: new[] { "execution_id", "id" });
                    table.ForeignKey(
                        name: "fk_break_point_executions_execution_id",
                        column: x => x.execution_id,
                        principalTable: "workflow_executions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "workflow_execution_prompts",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "text", nullable: false),
                    execution_state_id = table.Column<short>(type: "smallint", nullable: false),
                    execution_state_execution_id = table.Column<long>(type: "bigint", nullable: false),
                    is_satisfied = table.Column<bool>(type: "boolean", nullable: false),
                    prompt_type = table.Column<PromptType>(type: "prompt_type", nullable: false),
                    bool_value = table.Column<bool>(type: "boolean", nullable: true),
                    number_value = table.Column<double>(type: "double precision", nullable: true),
                    text_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_execution_responses", x => x.id);
                    table.ForeignKey(
                        name: "fk_execution_responses_execution_states_execution_state_id",
                        columns: x => new { x.execution_state_id, x.execution_state_execution_id },
                        principalTable: "workflow_execution_states",
                        principalColumns: new[] { "id", "execution_id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "c95641ac-af67-48ae-9c67-d6502c01a811", "AQAAAAIAAYagAAAAEJxdaJHTlJvbutlomf5EE65ICyxSgf74AZx7ZVESoCP7pSfvuf9YywFyhksP57ucFA==" });

            migrationBuilder.CreateIndex(
                name: "ix_runbooks_workflow_id_workflow_revision",
                table: "runbooks",
                columns: new[] { "workflow_id", "workflow_revision" });

            migrationBuilder.CreateIndex(
                name: "ix_workflow_breakpoints_execution_id_execution_state_id",
                table: "workflow_breakpoints",
                columns: new[] { "execution_id", "execution_state_id" });

            migrationBuilder.CreateIndex(
                name: "ix_workflow_execution_prompts_execution_state_id_execution_sta",
                table: "workflow_execution_prompts",
                columns: new[] { "execution_state_id", "execution_state_execution_id" });

            migrationBuilder.CreateIndex(
                name: "ix_workflow_executions_workflow_id_workflow_revision",
                table: "workflow_executions",
                columns: new[] { "workflow_id", "workflow_revision" });

            migrationBuilder.CreateIndex(
                name: "ix_workflows_org_id",
                table: "workflows",
                column: "org_id");

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_workflows_workflow_id",
                table: "runbooks",
                columns: new[] { "workflow_id", "workflow_revision" },
                principalTable: "workflows",
                principalColumns: new[] { "id", "revision" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_workflows_workflow_id",
                table: "runbooks");

            migrationBuilder.DropTable(
                name: "workflow_breakpoints");

            migrationBuilder.DropTable(
                name: "workflow_execution_prompts");

            migrationBuilder.DropTable(
                name: "workflow_execution_states");

            migrationBuilder.DropTable(
                name: "workflow_executions");

            migrationBuilder.DropTable(
                name: "workflows");

            migrationBuilder.DropIndex(
                name: "ix_runbooks_workflow_id_workflow_revision",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "workflow_id",
                table: "runbooks");

            migrationBuilder.DropColumn(
                name: "workflow_revision",
                table: "runbooks");

            migrationBuilder.DropSequence(
                name: "EntityFrameworkHiLoSequence");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:Enum:execution_state_status", "pending,running,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "2edafe17-3f8b-4d74-b97f-3878584e54ea", "AQAAAAIAAYagAAAAEL2WesXLIy9aAMk0LcMZl+let/r/wJk68Rn6bP3tF1NZeB+pO2wvJR5jovGWfz+O8g==" });
        }
    }
}
