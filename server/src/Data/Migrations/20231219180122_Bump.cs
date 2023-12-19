using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval,ack")
                .Annotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .Annotation("Npgsql:Enum:step_type", "task,prompt,pass,success,fail,group")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval,ack")
                .OldAnnotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .OldAnnotation("Npgsql:Enum:step_type", "task,prompt,pass,success,fail")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "wf_responses",
                type: "timestamp with time zone",
                nullable: true,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "updated_at",
                table: "wf_responses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AlterColumn<JsonElement>(
                name: "data",
                table: "wf_data",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(JsonElement),
                oldType: "json");

            migrationBuilder.CreateIndex(
                name: "ix_execution_responses_author_id",
                table: "wf_responses",
                column: "author_id");

            migrationBuilder.CreateIndex(
                name: "ix_executions_author_id",
                table: "wf_executions",
                column: "author_id");

            migrationBuilder.AddForeignKey(
                name: "fk_executions_users_author_id",
                table: "wf_executions",
                column: "author_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_execution_responses_asp_net_users_author_id",
                table: "wf_responses",
                column: "author_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_executions_users_author_id",
                table: "wf_executions");

            migrationBuilder.DropForeignKey(
                name: "fk_execution_responses_asp_net_users_author_id",
                table: "wf_responses");

            migrationBuilder.DropIndex(
                name: "ix_execution_responses_author_id",
                table: "wf_responses");

            migrationBuilder.DropIndex(
                name: "ix_executions_author_id",
                table: "wf_executions");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "wf_responses");

            migrationBuilder.DropColumn(
                name: "updated_at",
                table: "wf_responses");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval,ack")
                .Annotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .Annotation("Npgsql:Enum:step_type", "task,prompt,pass,success,fail")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval,ack")
                .OldAnnotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .OldAnnotation("Npgsql:Enum:step_type", "task,prompt,pass,success,fail,group")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.AlterColumn<JsonElement>(
                name: "data",
                table: "wf_data",
                type: "json",
                nullable: false,
                oldClrType: typeof(JsonElement),
                oldType: "jsonb");
        }
    }
}
