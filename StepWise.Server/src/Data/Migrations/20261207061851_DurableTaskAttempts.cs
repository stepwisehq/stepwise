using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Server.src.Data.Migrations;

/// <inheritdoc />
public partial class _20261207061851_DurableTaskAttempts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "attempt_status",
            table: "wf_steps",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "error_code",
            table: "wf_runs",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "error_cause",
            table: "wf_runs",
            type: "text",
            nullable: true);

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "attempt_status",
            table: "wf_steps");

        migrationBuilder.DropColumn(
            name: "error_code",
            table: "wf_runs");

        migrationBuilder.DropColumn(
            name: "error_cause",
            table: "wf_runs");

    }
}
