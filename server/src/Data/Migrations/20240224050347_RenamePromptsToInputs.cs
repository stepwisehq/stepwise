using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using StepWise.Orchestration;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenamePromptsToInputs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_execution_responses_execution_prompts_prompt_id",
                table: "wf_responses");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_responses_wf_prompts_ack_prompt_id",
                table: "wf_responses");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_responses_wf_prompts_approval_prompt_id",
                table: "wf_responses");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_responses_wf_steps_prompt_step_id",
                table: "wf_responses");

            migrationBuilder.RenameTable(
                name: "wf_prompts",
                newName: "wf_inputs");

            migrationBuilder.RenameColumn(
                name: "prompt_type",
                table: "wf_inputs",
                newName: "input_type");

            migrationBuilder.DropPrimaryKey(
                name: "pk_execution_prompts",
                table: "wf_inputs");

            migrationBuilder.AddPrimaryKey(
                name: "pk_wf_inputs",
                column: "id",
                table: "wf_inputs");

            migrationBuilder.RenameIndex(
                name: "ix_wf_prompts_step_id_key",
                table: "wf_inputs",
                newName: "ix_wf_inputs_step_id_key");

            migrationBuilder.DropForeignKey(
                name: "fk_execution_prompts_execution_steps_step_id",
                table: "wf_inputs");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_inputs_wf_steps_step_id",
                table: "wf_inputs",
                column: "step_id",
                principalTable: "wf_steps",
                principalColumn: "id");

            migrationBuilder.RenameColumn(
                name: "prompt_step_id",
                table: "wf_responses",
                newName: "input_step_id");

            migrationBuilder.RenameColumn(
                name: "prompt_id",
                table: "wf_responses",
                newName: "input_id");

            migrationBuilder.RenameColumn(
                name: "approval_prompt_id",
                table: "wf_responses",
                newName: "approval_input_id");

            migrationBuilder.RenameColumn(
                name: "ack_prompt_id",
                table: "wf_responses",
                newName: "ack_input_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_responses_prompt_step_id",
                table: "wf_responses",
                newName: "ix_wf_responses_input_step_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_responses_approval_prompt_id",
                table: "wf_responses",
                newName: "ix_wf_responses_approval_input_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_responses_ack_prompt_id",
                table: "wf_responses",
                newName: "ix_wf_responses_ack_input_id");

            migrationBuilder.RenameIndex(
                name: "ix_execution_responses_prompt_id",
                table: "wf_responses",
                newName: "ix_execution_responses_input_id");


            migrationBuilder.Sql("ALTER TYPE prompt_type RENAME TO input_type");
            migrationBuilder.Sql("ALTER TYPE step_type RENAME VALUE 'prompt' TO 'input'");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_responses_wf_inputs_input_id",
                table: "wf_responses",
                column: "input_id",
                principalTable: "wf_inputs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_wf_responses_wf_inputs_ack_input_id",
                table: "wf_responses",
                column: "ack_input_id",
                principalTable: "wf_inputs",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_responses_wf_inputs_approval_input_id",
                table: "wf_responses",
                column: "approval_input_id",
                principalTable: "wf_inputs",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_responses_wf_steps_input_step_id",
                table: "wf_responses",
                column: "input_step_id",
                principalTable: "wf_steps",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_wf_responses_wf_inputs_input_id",
                table: "wf_responses");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_responses_wf_inputs_ack_input_id",
                table: "wf_responses");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_responses_wf_inputs_approval_input_id",
                table: "wf_responses");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_responses_wf_steps_input_step_id",
                table: "wf_responses");

            migrationBuilder.RenameTable(
                name: "wf_inputs",
                newName: "wf_prompts");

            migrationBuilder.RenameColumn(
                name: "input_type",
                table: "wf_prompts",
                newName: "prompt_type");

            migrationBuilder.DropPrimaryKey(
                name: "pk_wf_inputs",
                table: "wf_prompts");

            migrationBuilder.AddPrimaryKey(
                name: "pk_execution_prompts",
                column: "id",
                table: "wf_prompts");

            migrationBuilder.RenameIndex(
                name: "ix_wf_inputs_step_id_key",
                table: "wf_prompts",
                newName: "ix_wf_prompts_step_id_key");

            migrationBuilder.DropForeignKey(
                name: "fk_wf_inputs_wf_steps_step_id",
                table: "wf_prompts");

            migrationBuilder.AddForeignKey(
                name: "fk_execution_prompts_execution_steps_step_id",
                table: "wf_prompts",
                column: "step_id",
                principalTable: "wf_steps",
                principalColumn: "id");

            migrationBuilder.RenameColumn(
                name: "input_step_id",
                table: "wf_responses",
                newName: "prompt_step_id");

            migrationBuilder.RenameColumn(
                name: "input_id",
                table: "wf_responses",
                newName: "prompt_id");

            migrationBuilder.RenameColumn(
                name: "approval_input_id",
                table: "wf_responses",
                newName: "approval_prompt_id");

            migrationBuilder.RenameColumn(
                name: "ack_input_id",
                table: "wf_responses",
                newName: "ack_prompt_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_responses_input_step_id",
                table: "wf_responses",
                newName: "ix_wf_responses_prompt_step_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_responses_approval_input_id",
                table: "wf_responses",
                newName: "ix_wf_responses_approval_prompt_id");

            migrationBuilder.RenameIndex(
                name: "ix_wf_responses_ack_input_id",
                table: "wf_responses",
                newName: "ix_wf_responses_ack_prompt_id");

            migrationBuilder.RenameIndex(
                name: "ix_execution_responses_input_id",
                table: "wf_responses",
                newName: "ix_execution_responses_prompt_id");

            migrationBuilder.Sql("ALTER TYPE input_type RENAME TO prompt_type");
            migrationBuilder.Sql("ALTER TYPE step_type RENAME VALUE 'input' TO 'prompt'");

            migrationBuilder.AddForeignKey(
                name: "fk_execution_responses_execution_prompts_prompt_id",
                table: "wf_responses",
                column: "prompt_id",
                principalTable: "wf_prompts",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_wf_responses_wf_prompts_ack_prompt_id",
                table: "wf_responses",
                column: "ack_prompt_id",
                principalTable: "wf_prompts",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_responses_wf_prompts_approval_prompt_id",
                table: "wf_responses",
                column: "approval_prompt_id",
                principalTable: "wf_prompts",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_wf_responses_wf_steps_prompt_step_id",
                table: "wf_responses",
                column: "prompt_step_id",
                principalTable: "wf_steps",
                principalColumn: "id");
        }
    }
}
