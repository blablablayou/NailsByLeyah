using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NailsByLeah.Api.Data.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// Two active bookings (awaiting payment, pending or confirmed; not deleted) can't share time on the same day. The
    /// app already checks this under the day lock; this is the database's own rule, so a bypass can't double-book.
    /// Each booking's time is one half-open range (start included, end excluded), so back-to-back bookings are fine.
    /// No rows overlap in the test database, so the constraint can be added without touching data.
    /// </remarks>
    public partial class AddBookingOverlapConstraint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
ALTER TABLE bookings ADD CONSTRAINT ex_bookings_no_overlap
    EXCLUDE USING gist (tsrange(booking_date + start_time, booking_date + start_time + make_interval(mins => duration_minutes)) WITH &&)
    WHERE (status IN ('AwaitingPayment', 'Pending', 'Confirmed') AND NOT is_deleted);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE bookings DROP CONSTRAINT IF EXISTS ex_bookings_no_overlap;");
        }
    }
}
