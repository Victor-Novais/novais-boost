using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaisBoost.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "admin_users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "text", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    totp_secret_enc = table.Column<string>(type: "text", nullable: true),
                    failed_attempts = table.Column<int>(type: "integer", nullable: false),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_admin_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "alerts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    key = table.Column<string>(type: "text", nullable: false),
                    severity = table.Column<string>(type: "text", nullable: false),
                    opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resolved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    details = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alerts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "beta_codes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code_hash = table.Column<string>(type: "text", nullable: false),
                    label = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_beta_codes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "installations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pc_name = table.Column<string>(type: "text", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    first_seen = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_seen = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    app_version = table.Column<string>(type: "text", nullable: false),
                    hw_class = table.Column<string>(type: "text", nullable: false),
                    windows_build = table.Column<string>(type: "text", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    suspect = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_installations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "server_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    stopped_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    label = table.Column<string>(type: "text", nullable: false),
                    backup_ok = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_server_sessions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "settings",
                columns: table => new
                {
                    key = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settings", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "audit_log",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    admin_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "text", nullable: false),
                    target = table.Column<string>(type: "text", nullable: true),
                    details = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_log", x => x.id);
                    table.ForeignKey(
                        name: "FK_audit_log_admin_users_admin_id",
                        column: x => x.admin_id,
                        principalTable: "admin_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "community_results",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cpu = table.Column<string>(type: "text", nullable: false),
                    gpu = table.Column<string>(type: "text", nullable: false),
                    ram_gb = table.Column<int>(type: "integer", nullable: false),
                    ram_mts = table.Column<int>(type: "integer", nullable: false),
                    windows_build = table.Column<string>(type: "text", nullable: false),
                    month = table.Column<string>(type: "text", nullable: false),
                    tweak = table.Column<string>(type: "text", nullable: false),
                    group = table.Column<string>(type: "text", nullable: false),
                    game = table.Column<string>(type: "text", nullable: false),
                    verdict = table.Column<string>(type: "text", nullable: false),
                    average_fps_change = table.Column<double>(type: "double precision", nullable: false),
                    one_percent_low_change = table.Column<double>(type: "double precision", nullable: false),
                    ci_low_percent = table.Column<double>(type: "double precision", nullable: false),
                    ci_high_percent = table.Column<double>(type: "double precision", nullable: false),
                    app_version = table.Column<string>(type: "text", nullable: false),
                    hw_class = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_community_results", x => x.id);
                    table.ForeignKey(
                        name: "FK_community_results_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "error_reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    app_version = table.Column<string>(type: "text", nullable: false),
                    windows_build = table.Column<string>(type: "text", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    message = table.Column<string>(type: "text", nullable: false),
                    stack_signature = table.Column<string>(type: "text", nullable: false),
                    body = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_error_reports", x => x.id);
                    table.ForeignKey(
                        name: "FK_error_reports_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reports_raw",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sha256 = table.Column<string>(type: "text", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    body = table.Column<string>(type: "jsonb", nullable: false),
                    projected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    projection_error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reports_raw", x => x.id);
                    table.ForeignKey(
                        name: "FK_reports_raw_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "runs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    report_id = table.Column<Guid>(type: "uuid", nullable: false),
                    installation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    duration_ms = table.Column<long>(type: "bigint", nullable: false),
                    mode = table.Column<string>(type: "text", nullable: false),
                    level = table.Column<string>(type: "text", nullable: true),
                    game = table.Column<string>(type: "text", nullable: true),
                    profile = table.Column<string>(type: "text", nullable: true),
                    app_version = table.Column<string>(type: "text", nullable: false),
                    windows_version = table.Column<string>(type: "text", nullable: true),
                    windows_build = table.Column<string>(type: "text", nullable: true),
                    windows_edition = table.Column<string>(type: "text", nullable: true),
                    cpu = table.Column<string>(type: "text", nullable: true),
                    cpu_vendor = table.Column<string>(type: "text", nullable: true),
                    gpu = table.Column<string>(type: "text", nullable: true),
                    gpu_vendor = table.Column<string>(type: "text", nullable: true),
                    ram_gb = table.Column<double>(type: "double precision", nullable: true),
                    ram_mts = table.Column<int>(type: "integer", nullable: true),
                    is_notebook = table.Column<bool>(type: "boolean", nullable: true),
                    on_battery = table.Column<bool>(type: "boolean", nullable: true),
                    health_before = table.Column<int>(type: "integer", nullable: true),
                    health_after = table.Column<int>(type: "integer", nullable: true),
                    gain_index = table.Column<double>(type: "double precision", nullable: true),
                    gain_ci_low = table.Column<double>(type: "double precision", nullable: true),
                    gain_ci_high = table.Column<double>(type: "double precision", nullable: true),
                    gain_cv = table.Column<double>(type: "double precision", nullable: true),
                    opinion_rating = table.Column<int>(type: "integer", nullable: true),
                    opinion_comment = table.Column<string>(type: "text", nullable: true),
                    restore_point_created = table.Column<bool>(type: "boolean", nullable: true),
                    backup_id = table.Column<string>(type: "text", nullable: true),
                    complete = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_runs", x => x.id);
                    table.ForeignKey(
                        name: "FK_runs_installations_installation_id",
                        column: x => x.installation_id,
                        principalTable: "installations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_runs_reports_raw_report_id",
                        column: x => x.report_id,
                        principalTable: "reports_raw",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "run_errors",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stage = table.Column<string>(type: "text", nullable: false),
                    type = table.Column<string>(type: "text", nullable: true),
                    message = table.Column<string>(type: "text", nullable: false),
                    signature = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_run_errors", x => x.id);
                    table.ForeignKey(
                        name: "FK_run_errors_runs_run_id",
                        column: x => x.run_id,
                        principalTable: "runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "run_metrics",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    phase = table.Column<string>(type: "text", nullable: false),
                    key = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<double>(type: "double precision", nullable: true),
                    unit = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_run_metrics", x => x.id);
                    table.ForeignKey(
                        name: "FK_run_metrics_runs_run_id",
                        column: x => x.run_id,
                        principalTable: "runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "run_problems",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    phase = table.Column<string>(type: "text", nullable: false),
                    rule_id = table.Column<string>(type: "text", nullable: false),
                    severity = table.Column<string>(type: "text", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_run_problems", x => x.id);
                    table.ForeignKey(
                        name: "FK_run_problems_runs_run_id",
                        column: x => x.run_id,
                        principalTable: "runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "run_repairs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    repair_id = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_run_repairs", x => x.id);
                    table.ForeignKey(
                        name: "FK_run_repairs_runs_run_id",
                        column: x => x.run_id,
                        principalTable: "runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "run_tweaks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    run_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tweak_id = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    planned = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    reason_detail = table.Column<string>(type: "text", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true),
                    requires_reboot = table.Column<bool>(type: "boolean", nullable: false),
                    values = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_run_tweaks", x => x.id);
                    table.ForeignKey(
                        name: "FK_run_tweaks_runs_run_id",
                        column: x => x.run_id,
                        principalTable: "runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_admin_users_email",
                table: "admin_users",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_alerts_kind_key",
                table: "alerts",
                columns: new[] { "kind", "key" },
                unique: true,
                filter: "resolved_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_audit_log_admin_id",
                table: "audit_log",
                column: "admin_id");

            migrationBuilder.CreateIndex(
                name: "IX_audit_log_at",
                table: "audit_log",
                column: "at");

            migrationBuilder.CreateIndex(
                name: "IX_beta_codes_code_hash",
                table: "beta_codes",
                column: "code_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_community_results_installation_id",
                table: "community_results",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "IX_community_results_tweak_hw_class",
                table: "community_results",
                columns: new[] { "tweak", "hw_class" });

            migrationBuilder.CreateIndex(
                name: "IX_error_reports_installation_id",
                table: "error_reports",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "IX_error_reports_stack_signature",
                table: "error_reports",
                column: "stack_signature");

            migrationBuilder.CreateIndex(
                name: "IX_installations_hw_class",
                table: "installations",
                column: "hw_class");

            migrationBuilder.CreateIndex(
                name: "IX_installations_last_seen",
                table: "installations",
                column: "last_seen");

            migrationBuilder.CreateIndex(
                name: "IX_installations_token_hash",
                table: "installations",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_reports_raw_installation_id_received_at",
                table: "reports_raw",
                columns: new[] { "installation_id", "received_at" });

            migrationBuilder.CreateIndex(
                name: "IX_reports_raw_sha256",
                table: "reports_raw",
                column: "sha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_run_errors_run_id",
                table: "run_errors",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "IX_run_errors_signature",
                table: "run_errors",
                column: "signature");

            migrationBuilder.CreateIndex(
                name: "IX_run_metrics_key_phase",
                table: "run_metrics",
                columns: new[] { "key", "phase" });

            migrationBuilder.CreateIndex(
                name: "IX_run_metrics_run_id",
                table: "run_metrics",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "IX_run_problems_rule_id_phase",
                table: "run_problems",
                columns: new[] { "rule_id", "phase" });

            migrationBuilder.CreateIndex(
                name: "IX_run_problems_run_id",
                table: "run_problems",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "IX_run_repairs_repair_id",
                table: "run_repairs",
                column: "repair_id");

            migrationBuilder.CreateIndex(
                name: "IX_run_repairs_run_id",
                table: "run_repairs",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "IX_run_tweaks_run_id",
                table: "run_tweaks",
                column: "run_id");

            migrationBuilder.CreateIndex(
                name: "IX_run_tweaks_tweak_id_status",
                table: "run_tweaks",
                columns: new[] { "tweak_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_runs_app_version",
                table: "runs",
                column: "app_version");

            migrationBuilder.CreateIndex(
                name: "IX_runs_cpu_vendor_gpu_vendor",
                table: "runs",
                columns: new[] { "cpu_vendor", "gpu_vendor" });

            migrationBuilder.CreateIndex(
                name: "IX_runs_installation_id",
                table: "runs",
                column: "installation_id");

            migrationBuilder.CreateIndex(
                name: "IX_runs_report_id",
                table: "runs",
                column: "report_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_runs_started_at",
                table: "runs",
                column: "started_at");

            migrationBuilder.CreateIndex(
                name: "IX_server_sessions_started_at",
                table: "server_sessions",
                column: "started_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "alerts");

            migrationBuilder.DropTable(
                name: "audit_log");

            migrationBuilder.DropTable(
                name: "beta_codes");

            migrationBuilder.DropTable(
                name: "community_results");

            migrationBuilder.DropTable(
                name: "error_reports");

            migrationBuilder.DropTable(
                name: "run_errors");

            migrationBuilder.DropTable(
                name: "run_metrics");

            migrationBuilder.DropTable(
                name: "run_problems");

            migrationBuilder.DropTable(
                name: "run_repairs");

            migrationBuilder.DropTable(
                name: "run_tweaks");

            migrationBuilder.DropTable(
                name: "server_sessions");

            migrationBuilder.DropTable(
                name: "settings");

            migrationBuilder.DropTable(
                name: "admin_users");

            migrationBuilder.DropTable(
                name: "runs");

            migrationBuilder.DropTable(
                name: "reports_raw");

            migrationBuilder.DropTable(
                name: "installations");
        }
    }
}
