using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_users_user_id",
                table: "attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_doc_commits_users_user_id",
                table: "doc_commits");

            migrationBuilder.DropForeignKey(
                name: "fk_docs_asp_net_users_user_id",
                table: "docs");

            migrationBuilder.DropIndex(
                name: "ix_runbook_fts_org_id_author_id_name_contributor_ids_search_ve",
                table: "runbook_fts");

            migrationBuilder.RenameColumn(
                name: "user_id",
                table: "docs",
                newName: "author_id");

            migrationBuilder.RenameIndex(
                name: "ix_docs_user_id",
                table: "docs",
                newName: "ix_docs_author_id");

            migrationBuilder.RenameColumn(
                name: "user_id",
                table: "doc_commits",
                newName: "author_id");

            migrationBuilder.RenameIndex(
                name: "ix_doc_commits_user_id",
                table: "doc_commits",
                newName: "ix_doc_commits_author_id");

            migrationBuilder.RenameColumn(
                name: "user_id",
                table: "attachments",
                newName: "author_id");

            migrationBuilder.RenameIndex(
                name: "ix_attachments_user_id",
                table: "attachments",
                newName: "ix_attachments_author_id");

            migrationBuilder.CreateIndex(
                name: "ix_runbook_fts_org_id_author_id_name_contributor_ids_search_ve",
                table: "runbook_fts",
                columns: new[] { "org_id", "author_id", "name", "contributor_ids", "search_vector" })
                .Annotation("Npgsql:IndexMethod", "GIN")
                .Annotation("Npgsql:IndexOperators", new[] { null, null, "gin_trgm_ops", null, null });

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_users_author_id",
                table: "attachments",
                column: "author_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_doc_commits_users_author_id",
                table: "doc_commits",
                column: "author_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_docs_asp_net_users_author_id",
                table: "docs",
                column: "author_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_users_author_id",
                table: "attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_doc_commits_users_author_id",
                table: "doc_commits");

            migrationBuilder.DropForeignKey(
                name: "fk_docs_asp_net_users_author_id",
                table: "docs");

            migrationBuilder.DropIndex(
                name: "ix_runbook_fts_org_id_author_id_name_contributor_ids_search_ve",
                table: "runbook_fts");

            migrationBuilder.RenameColumn(
                name: "author_id",
                table: "docs",
                newName: "user_id");

            migrationBuilder.RenameIndex(
                name: "ix_docs_author_id",
                table: "docs",
                newName: "ix_docs_user_id");

            migrationBuilder.RenameColumn(
                name: "author_id",
                table: "doc_commits",
                newName: "user_id");

            migrationBuilder.RenameIndex(
                name: "ix_doc_commits_author_id",
                table: "doc_commits",
                newName: "ix_doc_commits_user_id");

            migrationBuilder.RenameColumn(
                name: "author_id",
                table: "attachments",
                newName: "user_id");

            migrationBuilder.RenameIndex(
                name: "ix_attachments_author_id",
                table: "attachments",
                newName: "ix_attachments_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_runbook_fts_org_id_author_id_name_contributor_ids_search_ve",
                table: "runbook_fts",
                columns: new[] { "org_id", "author_id", "name", "contributor_ids", "search_vector" })
                .Annotation("Npgsql:IndexMethod", "GIN")
                .Annotation("Npgsql:IndexOperators", new[] { null, null, "gin_trgm_ops", null, null, null });

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_users_user_id",
                table: "attachments",
                column: "user_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_doc_commits_users_user_id",
                table: "doc_commits",
                column: "user_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_docs_asp_net_users_user_id",
                table: "docs",
                column: "user_id",
                principalTable: "asp_net_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
