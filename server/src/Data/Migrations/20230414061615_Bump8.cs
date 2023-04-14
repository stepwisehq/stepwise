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

            migrationBuilder.CreateTable(
                name: "executions",
                columns: table => new
                {
                    id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<ExecutionStatus>(type: "execution_status", nullable: false),
                    current_state = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_executions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "workflows",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    definition = table.Column<string>(type: "json", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_workflows", x => x.id);
                    table.ForeignKey(
                        name: "fk_workflows_orgs_org_id",
                        column: x => x.org_id,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "break_point",
                columns: table => new
                {
                    id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<ExecutionStateStatus>(type: "execution_state_status", nullable: false),
                    execution_id = table.Column<decimal>(type: "numeric(20,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_break_point", x => x.id);
                    table.ForeignKey(
                        name: "fk_break_point_executions_execution_id",
                        column: x => x.execution_id,
                        principalTable: "executions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "execution_states",
                columns: table => new
                {
                    id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<ExecutionStateStatus>(type: "execution_state_status", nullable: false),
                    execution_id = table.Column<decimal>(type: "numeric(20,0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_execution_states", x => x.id);
                    table.ForeignKey(
                        name: "fk_execution_states_executions_execution_id",
                        column: x => x.execution_id,
                        principalTable: "executions",
                        principalColumn: "id");
                });

            migrationBuilder.CreateTable(
                name: "execution_prompt",
                columns: table => new
                {
                    id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    execution_state_id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    prompt_type = table.Column<PromptType>(type: "prompt_type", nullable: false),
                    value = table.Column<bool>(type: "boolean", nullable: true),
                    execution_prompt_text_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_execution_prompt", x => x.id);
                    table.ForeignKey(
                        name: "fk_execution_prompt_execution_states_execution_state_id",
                        column: x => x.execution_state_id,
                        principalTable: "execution_states",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "4642bde2-fd2f-4bde-93af-fb394c1b3ab2", "AQAAAAIAAYagAAAAEOe5DypIdWZVBdYVwH0KceGfz5Q/gvivcqyNMkioIF7fmkGqP0uDiIy9Q5cZeGjU5w==" });

            migrationBuilder.CreateIndex(
                name: "ix_break_point_execution_id",
                table: "break_point",
                column: "execution_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_prompt_execution_state_id",
                table: "execution_prompt",
                column: "execution_state_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_states_execution_id",
                table: "execution_states",
                column: "execution_id");

            migrationBuilder.CreateIndex(
                name: "ix_workflows_org_id",
                table: "workflows",
                column: "org_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "break_point");

            migrationBuilder.DropTable(
                name: "execution_prompt");

            migrationBuilder.DropTable(
                name: "workflows");

            migrationBuilder.DropTable(
                name: "execution_states");

            migrationBuilder.DropTable(
                name: "executions");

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
