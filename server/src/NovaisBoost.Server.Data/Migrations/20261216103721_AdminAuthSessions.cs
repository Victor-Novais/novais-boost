using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaisBoost.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdminAuthSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "last_totp_step",
                table: "admin_users",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "admin_auth_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    admin_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_auth_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_admin_auth_sessions_admin_users_admin_id",
                        column: x => x.admin_id,
                        principalTable: "admin_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "admin_login_challenges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    admin_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_login_challenges", x => x.id);
                    table.ForeignKey(
                        name: "FK_admin_login_challenges_admin_users_admin_id",
                        column: x => x.admin_id,
                        principalTable: "admin_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_admin_auth_sessions_admin_id",
                table: "admin_auth_sessions",
                column: "admin_id");

            migrationBuilder.CreateIndex(
                name: "IX_admin_auth_sessions_expires_at",
                table: "admin_auth_sessions",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_admin_auth_sessions_token_hash",
                table: "admin_auth_sessions",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_admin_login_challenges_admin_id",
                table: "admin_login_challenges",
                column: "admin_id");

            migrationBuilder.CreateIndex(
                name: "IX_admin_login_challenges_expires_at",
                table: "admin_login_challenges",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "IX_admin_login_challenges_token_hash",
                table: "admin_login_challenges",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "admin_auth_sessions");

            migrationBuilder.DropTable(
                name: "admin_login_challenges");

            migrationBuilder.DropColumn(
                name: "last_totp_step",
                table: "admin_users");
        }
    }
}
