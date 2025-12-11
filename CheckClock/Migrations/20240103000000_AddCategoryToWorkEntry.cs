using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CheckClock.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryToWorkEntry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "WorkEntries",
                type: "TEXT",
                nullable: false,
                defaultValue: "Дежурство");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Category",
                table: "WorkEntries");
        }
    }
}

