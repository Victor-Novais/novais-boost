using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NovaisBoost.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class StatsMaterializedViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE MATERIALIZED VIEW mv_tweak_stats AS
                SELECT t.tweak_id,
                       t.status,
                       COUNT(*)::bigint AS executions,
                       COUNT(DISTINCT r.installation_id)::bigint AS installations,
                       COUNT(*) FILTER (WHERE t.status = 'failed')::bigint AS failures,
                       MAX(r.started_at) AS last_seen
                FROM run_tweaks AS t
                INNER JOIN runs AS r ON r.id = t.run_id
                GROUP BY t.tweak_id, t.status
                WITH DATA;
                CREATE UNIQUE INDEX ux_mv_tweak_stats_key ON mv_tweak_stats (tweak_id, status);

                CREATE MATERIALIZED VIEW mv_rule_stats AS
                SELECT p.rule_id,
                       p.phase,
                       p.state,
                       p.severity,
                       COUNT(*)::bigint AS occurrences,
                       COUNT(DISTINCT r.installation_id)::bigint AS installations,
                       MAX(r.started_at) AS last_seen
                FROM run_problems AS p
                INNER JOIN runs AS r ON r.id = p.run_id
                GROUP BY p.rule_id, p.phase, p.state, p.severity
                WITH DATA;
                CREATE UNIQUE INDEX ux_mv_rule_stats_key ON mv_rule_stats (rule_id, phase, state, severity);

                CREATE MATERIALIZED VIEW mv_version_stats AS
                SELECT app_version,
                       COUNT(*)::bigint AS runs,
                       COUNT(DISTINCT installation_id)::bigint AS installations,
                       COUNT(*) FILTER (WHERE NOT complete)::bigint AS incomplete_runs,
                       MIN(started_at) AS first_run,
                       MAX(started_at) AS last_run
                FROM runs
                GROUP BY app_version
                WITH DATA;
                CREATE UNIQUE INDEX ux_mv_version_stats_key ON mv_version_stats (app_version);

                CREATE MATERIALIZED VIEW mv_hw_stats AS
                SELECT COALESCE(cpu_vendor, 'other') AS cpu_vendor,
                       COALESCE(gpu_vendor, 'other') AS gpu_vendor,
                       COUNT(*)::bigint AS runs,
                       COUNT(*) FILTER (WHERE gain_index IS NOT NULL)::bigint AS measured_runs,
                       AVG(gain_index) AS average_gain,
                       percentile_cont(0.5) WITHIN GROUP (ORDER BY gain_index) FILTER (WHERE gain_index IS NOT NULL) AS median_gain
                FROM runs
                GROUP BY COALESCE(cpu_vendor, 'other'), COALESCE(gpu_vendor, 'other')
                WITH DATA;
                CREATE UNIQUE INDEX ux_mv_hw_stats_key ON mv_hw_stats (cpu_vendor, gpu_vendor);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP MATERIALIZED VIEW IF EXISTS mv_hw_stats;
                DROP MATERIALIZED VIEW IF EXISTS mv_version_stats;
                DROP MATERIALIZED VIEW IF EXISTS mv_rule_stats;
                DROP MATERIALIZED VIEW IF EXISTS mv_tweak_stats;
                """);
        }
    }
}
