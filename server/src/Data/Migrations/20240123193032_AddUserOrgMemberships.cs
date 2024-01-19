using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserOrgMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_asp_net_users_orgs_org_id",
                table: "asp_net_users");

            migrationBuilder.AlterColumn<int>(
                name: "org_id",
                table: "asp_net_users",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.CreateTable(
                name: "user_org_memberships",
                columns: table => new
                {
                    org_id = table.Column<int>(type: "integer", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_primary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_org_memberships", x => new { x.org_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_user_org_memberships_orgs_org_id",
                        column: x => x.org_id,
                        principalTable: "orgs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_org_memberships_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_user_org_memberships_user_id",
                table: "user_org_memberships",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_asp_net_users_orgs_org_id",
                table: "asp_net_users",
                column: "org_id",
                principalTable: "orgs",
                principalColumn: "id");

            migrationBuilder.Sql(
            @"
                INSERT INTO user_org_memberships
                SELECT org_id, id user_id, '1' FROM asp_net_users;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_asp_net_users_orgs_org_id",
                table: "asp_net_users");

            migrationBuilder.DropTable(
                name: "user_org_memberships");

            migrationBuilder.AlterColumn<int>(
                name: "org_id",
                table: "asp_net_users",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "fk_asp_net_users_orgs_org_id",
                table: "asp_net_users",
                column: "org_id",
                principalTable: "orgs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
