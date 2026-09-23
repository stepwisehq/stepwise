using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class SemanticEmbeddingStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:input_type", "ack,approval,boolean,date,doc,file,float,int,number,string,text")
                .Annotation("Npgsql:Enum:run_status", "aborted,failed,running,succeeded,timed_out")
                .Annotation("Npgsql:Enum:step_status", "aborted,failed,pending,running,succeeded")
                .Annotation("Npgsql:Enum:step_type", "fail,group,input,pass,success,task")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .Annotation("Npgsql:PostgresExtension:vector", ",,")
                .OldAnnotation("Npgsql:Enum:input_type", "ack,approval,boolean,date,doc,file,float,int,number,string,text")
                .OldAnnotation("Npgsql:Enum:run_status", "aborted,failed,running,succeeded,timed_out")
                .OldAnnotation("Npgsql:Enum:step_status", "aborted,failed,pending,running,succeeded")
                .OldAnnotation("Npgsql:Enum:step_type", "fail,group,input,pass,success,task")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");

            migrationBuilder.CreateTable(
                name: "semantic_embeddings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    indexed_snapshot_version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_semantic_embeddings", x => x.id);
                    table.ForeignKey(
                        name: "fk_semantic_embeddings_docs_document_id",
                        column: x => x.document_id,
                        principalTable: "docs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "semantic_embedding_chunks",
                columns: table => new
                {
                    embedding_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordinal = table.Column<int>(type: "integer", nullable: false),
                    text = table.Column<string>(type: "text", nullable: false),
                    from_position = table.Column<int>(type: "integer", nullable: false),
                    to_position = table.Column<int>(type: "integer", nullable: false),
                    vector = table.Column<Vector>(type: "vector", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_semantic_embedding_chunks", x => new { x.embedding_id, x.ordinal });
                    table.ForeignKey(
                        name: "fk_semantic_embedding_chunks_semantic_embeddings_embedding_id",
                        column: x => x.embedding_id,
                        principalTable: "semantic_embeddings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_semantic_embeddings_document_id",
                table: "semantic_embeddings",
                column: "document_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_semantic_embeddings_org_id_workspace_id",
                table: "semantic_embeddings",
                columns: new[] { "org_id", "workspace_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "semantic_embedding_chunks");

            migrationBuilder.DropTable(
                name: "semantic_embeddings");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:input_type", "ack,approval,boolean,date,doc,file,float,int,number,string,text")
                .Annotation("Npgsql:Enum:run_status", "aborted,failed,running,succeeded,timed_out")
                .Annotation("Npgsql:Enum:step_status", "aborted,failed,pending,running,succeeded")
                .Annotation("Npgsql:Enum:step_type", "fail,group,input,pass,success,task")
                .Annotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .Annotation("Npgsql:PostgresExtension:citext", ",,")
                .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:Enum:input_type", "ack,approval,boolean,date,doc,file,float,int,number,string,text")
                .OldAnnotation("Npgsql:Enum:run_status", "aborted,failed,running,succeeded,timed_out")
                .OldAnnotation("Npgsql:Enum:step_status", "aborted,failed,pending,running,succeeded")
                .OldAnnotation("Npgsql:Enum:step_type", "fail,group,input,pass,success,task")
                .OldAnnotation("Npgsql:PostgresExtension:btree_gin", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:citext", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,")
                .OldAnnotation("Npgsql:PostgresExtension:vector", ",,");
        }
    }
}
