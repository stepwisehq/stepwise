using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StepWise.Data.Migrations
{
    /// <inheritdoc />
    public partial class Bump16 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_default",
                table: "workspaces",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "d875e7a4-241c-43de-af4c-e6a17d3fa6f3", "AQAAAAIAAYagAAAAEKS6qs4fkfFwiLdslqXFSb8oszP6evjeHDp8EQPzaJV5zarveca6K4p/tvmELbTjuA==" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_default",
                table: "workspaces");

            migrationBuilder.UpdateData(
                table: "asp_net_users",
                keyColumn: "id",
                keyValue: new Guid("b74ddd14-6340-4840-95c2-db12554843e5"),
                columns: new[] { "concurrency_stamp", "password_hash" },
                values: new object[] { "3b0bd102-2bc8-4dec-a579-d9842a419e93", "AQAAAAIAAYagAAAAEAtJn9d2QsNU8i6kPAm9PP5YT8FTTdACeQbu9Udi9HZGsjlAK5BViLSS1y+1mpVy+g==" });
        }
    }
}
