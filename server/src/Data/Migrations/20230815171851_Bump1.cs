using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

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
                name: "fk_runbooks_item_containers_item_container_id",
                table: "runbooks");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:execution_step_status", "pending,running,succeeded,failed")
                .Annotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval")
                .Annotation("Npgsql:Enum:step_type", "task,prompt,pass,success,fail")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:execution_step_status", "pending,running,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval")
                .OldAnnotation("Npgsql:Enum:step_type", "task,prompt,pass,success,fail")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.AlterColumn<Guid>(
                name: "item_container_id",
                table: "runbooks",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "runbook_fts",
                columns: table => new
                {
                    runbook_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    doc_string = table.Column<string>(type: "text", nullable: false),
                    search_vector = table.Column<NpgsqlTsVector>(type: "tsvector", nullable: true)
                        .Annotation("Npgsql:TsVectorConfig", "english")
                        .Annotation("Npgsql:TsVectorProperties", new[] { "name", "doc_string" })
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_runbook_fts", x => x.runbook_id);
                    table.ForeignKey(
                        name: "fk_runbook_fts_orgs_org_id",
                        column: x => x.org_id,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_runbook_fts_runbooks_runbook_id",
                        column: x => x.runbook_id,
                        principalTable: "runbooks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_runbook_fts_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_runbook_fts_org_id",
                table: "runbook_fts",
                column: "org_id");

            migrationBuilder.CreateIndex(
                name: "ix_runbook_fts_search_vector_org_id",
                table: "runbook_fts",
                columns: new[] { "search_vector", "org_id" })
                .Annotation("Npgsql:IndexMethod", "GIN");

            migrationBuilder.CreateIndex(
                name: "ix_runbook_fts_workspace_id",
                table: "runbook_fts",
                column: "workspace_id");

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_item_containers_item_container_id",
                table: "runbooks",
                column: "item_container_id",
                principalTable: "item_containers",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_runbooks_item_containers_item_container_id",
                table: "runbooks");

            migrationBuilder.DropTable(
                name: "runbook_fts");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:execution_step_status", "pending,running,succeeded,failed")
                .Annotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval")
                .Annotation("Npgsql:Enum:step_type", "task,prompt,pass,success,fail")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:execution_step_status", "pending,running,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval")
                .OldAnnotation("Npgsql:Enum:step_type", "task,prompt,pass,success,fail")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.AlterColumn<Guid>(
                name: "item_container_id",
                table: "runbooks",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddForeignKey(
                name: "fk_runbooks_item_containers_item_container_id",
                table: "runbooks",
                column: "item_container_id",
                principalTable: "item_containers",
                principalColumn: "id");
        }
    }
}
