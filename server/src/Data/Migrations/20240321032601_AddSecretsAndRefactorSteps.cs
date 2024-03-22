using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSecretsAndRefactorSteps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_wf_steps_run_id_key",
                table: "wf_steps");

            migrationBuilder.DropColumn(
                name: "name",
                table: "wf_steps");

            migrationBuilder.RenameColumn(
                name: "key",
                newName: "name",
                table: "wf_steps");

            migrationBuilder.CreateIndex(
                name: "ix_wf_steps_run_id_name",
                table: "wf_steps",
                columns: new[] { "run_id", "name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_wf_steps_run_id_name",
                table: "wf_steps");

            migrationBuilder.RenameColumn(
                name: "name",
                newName: "key",
                table: "wf_steps");

            migrationBuilder.AddColumn<string>(
                name: "name",
                table: "wf_steps",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_wf_steps_run_id_key",
                table: "wf_steps",
                columns: new[] { "run_id", "key" },
                unique: true);
        }
    }
}
