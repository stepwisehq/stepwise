using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using StepWise.Orchestration;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class RefactorInputSteps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wf_responses");

            migrationBuilder.DropColumn(
                name: "groups",
                table: "wf_inputs");

            migrationBuilder.DropColumn(
                name: "users",
                table: "wf_inputs");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:input_type", "boolean,text,doc,number,date,file,approval,ack,string,float,int")
                .Annotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .Annotation("Npgsql:Enum:step_type", "task,input,pass,success,fail,group")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:input_type", "boolean,text,doc,number,date,file,approval,ack")
                .OldAnnotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .OldAnnotation("Npgsql:Enum:step_type", "task,input,pass,success,fail,group")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.AddColumn<bool>(
                name: "approved",
                table: "wf_steps",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<List<Guid>>(
                name: "review_groups",
                table: "wf_steps",
                type: "uuid[]",
                nullable: true);

            migrationBuilder.AddColumn<List<Guid>>(
                name: "review_users",
                table: "wf_steps",
                type: "uuid[]",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "reviewed_at",
                table: "wf_steps",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reviewer_id",
                table: "wf_steps",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "submitted_at",
                table: "wf_steps",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "submitter_id",
                table: "wf_steps",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "value",
                table: "wf_inputs",
                type: "boolean",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_wf_steps_reviewer_id",
                table: "wf_steps",
                column: "reviewer_id");

            migrationBuilder.CreateIndex(
                name: "ix_wf_steps_submitter_id",
                table: "wf_steps",
                column: "submitter_id");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_steps_asp_net_users_reviewer_id",
                table: "wf_steps",
                column: "reviewer_id",
                principalTable: "asp_net_users",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_steps_asp_net_users_submitter_id",
                table: "wf_steps",
                column: "submitter_id",
                principalTable: "asp_net_users",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_wf_steps_asp_net_users_reviewer_id",
                table: "wf_steps");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_steps_asp_net_users_submitter_id",
                table: "wf_steps");

            migrationBuilder.DropIndex(
                name: "ix_wf_steps_reviewer_id",
                table: "wf_steps");

            migrationBuilder.DropIndex(
                name: "ix_wf_steps_submitter_id",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "approved",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "review_groups",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "review_users",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "reviewed_at",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "reviewer_id",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "submitted_at",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "submitter_id",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "value",
                table: "wf_inputs");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:input_type", "boolean,text,doc,number,date,file,approval,ack")
                .Annotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .Annotation("Npgsql:Enum:step_type", "task,input,pass,success,fail,group")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:input_type", "boolean,text,doc,number,date,file,approval,ack,string,float,int")
                .OldAnnotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .OldAnnotation("Npgsql:Enum:step_type", "task,input,pass,success,fail,group")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.AddColumn<List<Guid>>(
                name: "groups",
                table: "wf_inputs",
                type: "uuid[]",
                nullable: false);

            migrationBuilder.AddColumn<List<Guid>>(
                name: "users",
                table: "wf_inputs",
                type: "uuid[]",
                nullable: false);

            migrationBuilder.CreateTable(
                name: "wf_responses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    author_id = table.Column<Guid>(type: "uuid", nullable: false),
                    input_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: true),
                    input_step_id = table.Column<Guid>(type: "uuid", nullable: true),
                    step_id = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    response_type = table.Column<InputType>(type: "input_type", nullable: false),
                    ack_input_id = table.Column<Guid>(type: "uuid", nullable: true),
                    approval_input_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decision = table.Column<bool>(type: "boolean", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_execution_responses", x => x.id);
                    table.ForeignKey(
                        name: "fk_execution_responses_asp_net_users_author_id",
                        column: x => x.author_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_wf_responses_wf_inputs_input_id",
                        column: x => x.input_id,
                        principalTable: "wf_inputs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_wf_responses_wf_inputs_ack_input_id",
                        column: x => x.ack_input_id,
                        principalTable: "wf_inputs",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_wf_responses_wf_inputs_approval_input_id",
                        column: x => x.approval_input_id,
                        principalTable: "wf_inputs",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_wf_responses_wf_steps_input_step_id",
                        column: x => x.input_step_id,
                        principalTable: "wf_steps",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_execution_responses_author_id",
                table: "wf_responses",
                column: "author_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_responses_input_id",
                table: "wf_responses",
                column: "input_id");

            migrationBuilder.CreateIndex(
                name: "ix_wf_responses_ack_input_id",
                table: "wf_responses",
                column: "ack_input_id");

            migrationBuilder.CreateIndex(
                name: "ix_wf_responses_approval_input_id",
                table: "wf_responses",
                column: "approval_input_id");

            migrationBuilder.CreateIndex(
                name: "ix_wf_responses_input_step_id",
                table: "wf_responses",
                column: "input_step_id");

        }
    }
}
