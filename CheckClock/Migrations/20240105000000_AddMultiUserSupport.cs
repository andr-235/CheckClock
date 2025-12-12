using Microsoft.EntityFrameworkCore.Migrations;
using System;

#nullable disable

namespace CheckClock.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiUserSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                    Username = table.Column<string>(type: "TEXT", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                    LastLoginAt = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Username",
                table: "Users",
                column: "Username",
                unique: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "WorkEntries",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "ShiftTemplates",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_WorkEntries_UserId",
                table: "WorkEntries",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftTemplates_UserId",
                table: "ShiftTemplates",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ShiftTemplates_UserId",
                table: "ShiftTemplates");

            migrationBuilder.DropIndex(
                name: "IX_WorkEntries_UserId",
                table: "WorkEntries");

            migrationBuilder.DropIndex(
                name: "IX_Users_Username",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "ShiftTemplates");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "WorkEntries");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}

