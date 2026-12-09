using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Insightboard.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddChartCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ChartCount",
                table: "Dashboards",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChartCount",
                table: "Dashboards");
        }
    }
}
