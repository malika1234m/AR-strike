using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Strike.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CameraModes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "SoloWinner",
                table: "MatchResults",
                type: "uuid",
                nullable: true);

            migrationBuilder.InsertData(
                table: "GameModes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 4, "Search and Destroy" },
                    { 5, "Free-for-All" },
                    { 6, "Gun Game" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_MatchResults_SoloWinner",
                table: "MatchResults",
                column: "SoloWinner");

            migrationBuilder.AddForeignKey(
                name: "FK_MatchResults_Users_SoloWinner",
                table: "MatchResults",
                column: "SoloWinner",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MatchResults_Users_SoloWinner",
                table: "MatchResults");

            migrationBuilder.DropIndex(
                name: "IX_MatchResults_SoloWinner",
                table: "MatchResults");

            migrationBuilder.DeleteData(
                table: "GameModes",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "GameModes",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "GameModes",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DropColumn(
                name: "SoloWinner",
                table: "MatchResults");
        }
    }
}
