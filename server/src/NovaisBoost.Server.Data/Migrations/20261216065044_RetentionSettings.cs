using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaisBoost.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class RetentionSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("INSERT INTO settings (key, value) VALUES ('retention_months', '12'::jsonb) ON CONFLICT (key) DO NOTHING;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM settings WHERE key = 'retention_months' AND value = '12'::jsonb;");
        }
    }
}
