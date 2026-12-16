using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Strike.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ArenaSocial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Friends",
                columns: table => new
                {
                    Sender = table.Column<Guid>(type: "uuid", nullable: false),
                    Recipient = table.Column<Guid>(type: "uuid", nullable: false),
                    Accepted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Friends", x => new { x.Sender, x.Recipient });
                    table.ForeignKey(
                        name: "FK_Friends_Users_Recipient",
                        column: x => x.Recipient,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Friends_Users_Sender",
                        column: x => x.Sender,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "GameModes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 2, "Medic" },
                    { 3, "Energy Hunt" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reports_Created",
                table: "Reports",
                column: "Created");

            migrationBuilder.CreateIndex(
                name: "IX_Friends_Recipient",
                table: "Friends",
                column: "Recipient");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Friends");

            migrationBuilder.DropIndex(
                name: "IX_Reports_Created",
                table: "Reports");

            migrationBuilder.DeleteData(
                table: "GameModes",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "GameModes",
                keyColumn: "Id",
                keyValue: 3);
        }
    }
}
