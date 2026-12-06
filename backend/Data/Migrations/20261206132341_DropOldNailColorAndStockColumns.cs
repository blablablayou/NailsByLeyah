using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NailsByLeah.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DropOldNailColorAndStockColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "out_of_stock_colors",
                table: "salon_settings");

            migrationBuilder.DropColumn(
                name: "per_nail_colors",
                table: "bookings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "out_of_stock_colors",
                table: "salon_settings",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "per_nail_colors",
                table: "bookings",
                type: "character varying(600)",
                maxLength: 600,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "salon_settings",
                keyColumn: "id",
                keyValue: 1,
                column: "out_of_stock_colors",
                value: null);
        }
    }
}
