using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NailsByLeah.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class OutOfStockColorsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IF NOT EXISTS: the table may already exist on a database this was applied to by hand.
            migrationBuilder.Sql(@"
CREATE TABLE IF NOT EXISTS out_of_stock_colors (
    color character varying(20) NOT NULL CONSTRAINT pk_out_of_stock_colors PRIMARY KEY
);");
            // Copy the shades from the old JSON column, skipping anything that is not a shade-sized string.
            migrationBuilder.Sql(@"
INSERT INTO out_of_stock_colors (color)
SELECT DISTINCT trim(v.value)
FROM salon_settings s
CROSS JOIN LATERAL jsonb_array_elements_text(s.out_of_stock_colors::jsonb) AS v(value)
WHERE s.out_of_stock_colors IS NOT NULL
  AND s.out_of_stock_colors LIKE '[%'
  AND length(trim(v.value)) BETWEEN 1 AND 20
ON CONFLICT (color) DO NOTHING;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS out_of_stock_colors;");
        }
    }
}
