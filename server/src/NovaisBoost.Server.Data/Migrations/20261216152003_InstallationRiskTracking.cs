using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaisBoost.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class InstallationRiskTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "invalid_schema_count",
                table: "installations",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "invalid_schema_window_started_at",
                table: "installations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "suspect_marked_at",
                table: "installations",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "invalid_schema_count",
                table: "installations");

            migrationBuilder.DropColumn(
                name: "invalid_schema_window_started_at",
                table: "installations");

            migrationBuilder.DropColumn(
                name: "suspect_marked_at",
                table: "installations");
        }
    }
}
