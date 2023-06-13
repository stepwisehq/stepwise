using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump12 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_state_status", "pending,running,succeeded,failed")
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:Enum:execution_state_status", "pending,running,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval");

            migrationBuilder.AlterColumn<string>(
                name: "email_domain",
                table: "orgs",
                type: "citext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "2b5dd3ef-75d3-4665-8bbb-9b7f59d6c1b3", "AQAAAAIAAYagAAAAEP+hGAyLP/ABUXoUPF1lzy8thDpic/o+OAyLI+KpNjR0QrS6mRRjak0TVmukEfS0PQ==" });

            migrationBuilder.CreateIndex(
                name: "ix_orgs_email_domain",
                table: "orgs",
                column: "email_domain",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_orgs_email_domain",
                table: "orgs");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:execution_state_status", "pending,running,succeeded,failed")
                .Annotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval")
                .OldAnnotation("Npgsql:Enum:execution_state_status", "pending,running,succeeded,failed")
                .OldAnnotation("Npgsql:Enum:execution_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:prompt_type", "boolean,text,doc,number,date,file,approval")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,");

            migrationBuilder.AlterColumn<string>(
                name: "email_domain",
                table: "orgs",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "citext");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "881e13da-b0a8-4c59-bb25-27c53306964a", "AQAAAAIAAYagAAAAEFyOVExewcIMZtruIRQT+FlUi5d7LWLJHNkudnZRLbPGLf18njsS+wuzRicT6e/3Rw==" });
        }
    }
}
