using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CheckClock.Migrations
{
    /// <inheritdoc />
    public partial class AddStartEndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_WorkEntries_Start",
                table: "WorkEntries",
                column: "Start");

            migrationBuilder.CreateIndex(
                name: "IX_WorkEntries_End",
                table: "WorkEntries",
                column: "End");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WorkEntries_Start",
                table: "WorkEntries");

            migrationBuilder.DropIndex(
                name: "IX_WorkEntries_End",
                table: "WorkEntries");
        }
    }
}

