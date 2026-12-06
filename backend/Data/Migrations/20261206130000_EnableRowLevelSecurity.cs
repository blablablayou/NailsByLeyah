using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NailsByLeah.Api.Data;

#nullable disable

namespace NailsByLeah.Api.Data.Migrations
{
    /// <summary>
    /// Turns on Row Level Security for every public table. The app reads and writes through its own API, so it isn't
    /// affected: the database owner (postgres, which the app connects as) bypasses RLS. Without policies, the public
    /// Supabase API (anon and authenticated roles) sees no rows at all. Already applied to the test database by hand;
    /// ENABLE ROW LEVEL SECURITY does nothing where it is already on, so running this again is safe.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261206130000_EnableRowLevelSecurity")]
    public partial class EnableRowLevelSecurity : Migration
    {
        private static readonly string[] Tables =
        [
            "__EFMigrationsHistory", "addons", "audit_logs", "blocked_slots", "booking_addons", "booking_drafts",
            "booking_nail_colors", "bookings", "cancellations", "data_protection_keys", "feedback", "gallery_photos",
            "payments", "reference_images", "salon_settings", "services", "user_tokens", "users",
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables)
                migrationBuilder.Sql($"ALTER TABLE \"{table}\" ENABLE ROW LEVEL SECURITY;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables)
                migrationBuilder.Sql($"ALTER TABLE \"{table}\" DISABLE ROW LEVEL SECURITY;");
        }
    }
}
