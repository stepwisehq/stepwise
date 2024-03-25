using System;
using Microsoft.EntityFrameworkCore.Migrations;
using StepWise.KeyValueStorage;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddKeyValue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "secrets");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:input_type", "boolean,text,doc,number,date,file,approval,ack,string,float,int")
                .Annotation("Npgsql:Enum:key_value_type", "variable,secret")
                .Annotation("Npgsql:Enum:run_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .Annotation("Npgsql:Enum:step_type", "task,input,pass,success,fail,group")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:Enum:input_type", "boolean,text,doc,number,date,file,approval,ack,string,float,int")
                .OldAnnotation("Npgsql:Enum:run_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .OldAnnotation("Npgsql:Enum:step_type", "task,input,pass,success,fail,group")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateTable(
                name: "key_values",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<KeyValueType>(type: "key_value_type", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    workspace_id = table.Column<int>(type: "integer", nullable: true),
                    name = table.Column<string>(type: "citext", maxLength: 64, nullable: false),
                    value = table.Column<byte[]>(type: "bytea", maxLength: 32768, nullable: true),
                    key_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_key_values", x => x.id);
                    table.ForeignKey(
                        name: "fk_key_values_orgs_org_id",
                        column: x => x.org_id,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "keys",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    public_key = table.Column<byte[]>(type: "bytea", nullable: true),
                    private_key = table.Column<byte[]>(type: "bytea", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_keys", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_key_values_org_id_workspace_id_name_type",
                table: "key_values",
                columns: new[] { "org_id", "workspace_id", "name", "type" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "key_values");

            migrationBuilder.DropTable(
                name: "keys");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:input_type", "boolean,text,doc,number,date,file,approval,ack,string,float,int")
                .Annotation("Npgsql:Enum:run_status", "running,succeeded,failed,timed_out,aborted")
                .Annotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .Annotation("Npgsql:Enum:step_type", "task,input,pass,success,fail,group")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:Enum:input_type", "boolean,text,doc,number,date,file,approval,ack,string,float,int")
                .OldAnnotation("Npgsql:Enum:key_value_type", "variable,secret")
                .OldAnnotation("Npgsql:Enum:run_status", "running,succeeded,failed,timed_out,aborted")
                .OldAnnotation("Npgsql:Enum:step_status", "pending,running,succeeded,failed,aborted")
                .OldAnnotation("Npgsql:Enum:step_type", "task,input,pass,success,fail,group")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateTable(
                name: "secrets",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "citext", maxLength: 64, nullable: false),
                    value = table.Column<byte[]>(type: "bytea", maxLength: 32768, nullable: false),
                    workspace_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_secrets", x => x.id);
                    table.ForeignKey(
                        name: "fk_secrets_orgs_org_id",
                        column: x => x.org_id,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_secrets_org_id_workspace_id_name",
                table: "secrets",
                columns: new[] { "org_id", "workspace_id", "name" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }
    }
}
