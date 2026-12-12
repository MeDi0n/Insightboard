using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Insightboard.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddEditError : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EditError",
                table: "Dashboards",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EditError",
                table: "Dashboards");
        }
    }
}
