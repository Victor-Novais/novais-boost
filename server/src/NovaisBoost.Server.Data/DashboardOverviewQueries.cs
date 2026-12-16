using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace NovaisBoost.Server.Data;

public sealed record DailyReportCount(DateOnly Day, int Reports);

public sealed record DashboardOverviewStatistics(
    long TotalReports,
    long DelayedReports,
    long ActivePcs,
    long Runs7Days,
    long Runs30Days,
    long AppliedAndVerified,
    long AppliedUnverified,
    long FailedTweaks,
    double? AverageHealthBefore,
    double? AverageHealthAfter,
    double? MedianGain,
    IReadOnlyList<DailyReportCount> Activity);

public static class DashboardOverviewQueries
{
    public static async Task<DashboardOverviewStatistics> GetAsync(
        NovaisBoostDbContext database,
        RunQueryFilter filter,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(filter);
        if (filter.AppVersion?.Length > 64 || filter.HardwareClass?.Length > 32 || filter.WindowsBuild?.Length > 64 || filter.Mode?.Length > 32)
        {
            throw new ArgumentException("A dashboard filter exceeds its maximum length.", nameof(filter));
        }

        var connection = database.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                WITH base AS (
                    SELECT r.id, r.installation_id, r.started_at, raw.received_at,
                           r.health_before, r.health_after, r.gain_index, r.mode
                    FROM runs AS r
                    INNER JOIN installations AS i ON i.id = r.installation_id
                    INNER JOIN reports_raw AS raw ON raw.id = r.report_id
                    WHERE (@app_version IS NULL OR r.app_version = @app_version)
                      AND (@hardware_class IS NULL OR
                           @hardware_class = COALESCE(r.cpu_vendor, 'other') || '/' || COALESCE(r.gpu_vendor, 'other') OR
                           @hardware_class = COALESCE(r.cpu_vendor, 'other'))
                      AND (@windows_build IS NULL OR r.windows_build = @windows_build OR r.windows_version = @windows_build)
                      AND (@mode IS NULL OR r.mode = @mode)
                ), filtered AS (
                    SELECT * FROM base
                    WHERE (@from_utc IS NULL OR started_at >= @from_utc)
                      AND (@to_utc IS NULL OR started_at < @to_utc)
                ), totals AS (
                    SELECT COUNT(*) AS total_reports,
                           COUNT(*) FILTER (WHERE received_at - started_at > interval '1 minute') AS delayed_reports,
                           AVG(health_before)::double precision AS average_health_before,
                           AVG(health_after)::double precision AS average_health_after,
                           percentile_cont(0.5) WITHIN GROUP (ORDER BY gain_index)
                               FILTER (WHERE gain_index IS NOT NULL) AS median_gain
                    FROM filtered
                ), recent AS (
                    SELECT COUNT(*) FILTER (WHERE started_at >= @now_utc - interval '7 days') AS runs_7_days,
                           COUNT(*) FILTER (WHERE started_at >= @now_utc - interval '30 days') AS runs_30_days,
                           COUNT(DISTINCT installation_id) FILTER (WHERE started_at >= @now_utc - interval '30 days') AS active_pcs
                    FROM base
                ), tweak_totals AS (
                    SELECT COUNT(*) FILTER (WHERE t.status = 'appliedVerified') AS applied_verified,
                           COUNT(*) FILTER (WHERE t.status = 'appliedUnverified') AS applied_unverified,
                           COUNT(*) FILTER (WHERE t.status = 'failed') AS failed_tweaks
                    FROM run_tweaks AS t
                    INNER JOIN filtered AS f ON f.id = t.run_id
                    WHERE f.mode = 'apply'
                )
                SELECT totals.total_reports, totals.delayed_reports,
                       recent.active_pcs, recent.runs_7_days, recent.runs_30_days,
                       tweak_totals.applied_verified, tweak_totals.applied_unverified, tweak_totals.failed_tweaks,
                       totals.average_health_before, totals.average_health_after, totals.median_gain
                FROM totals CROSS JOIN recent CROSS JOIN tweak_totals
                """;
            AddText(command, "app_version", filter.AppVersion);
            AddText(command, "hardware_class", filter.HardwareClass);
            AddText(command, "windows_build", filter.WindowsBuild);
            AddText(command, "mode", filter.Mode);
            AddTimestamp(command, "from_utc", filter.From);
            AddTimestamp(command, "to_utc", filter.To);
            AddTimestamp(command, "now_utc", now);

            long totalReports;
            long delayedReports;
            long activePcs;
            long runs7Days;
            long runs30Days;
            long appliedVerified;
            long appliedUnverified;
            long failedTweaks;
            double? healthBefore;
            double? healthAfter;
            double? medianGain;
            await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
            {
                if (!await reader.ReadAsync(cancellationToken))
                {
                    throw new InvalidOperationException("The dashboard aggregate query returned no result.");
                }

                totalReports = reader.GetInt64(0);
                delayedReports = reader.GetInt64(1);
                activePcs = reader.GetInt64(2);
                runs7Days = reader.GetInt64(3);
                runs30Days = reader.GetInt64(4);
                appliedVerified = reader.GetInt64(5);
                appliedUnverified = reader.GetInt64(6);
                failedTweaks = reader.GetInt64(7);
                healthBefore = reader.IsDBNull(8) ? null : reader.GetDouble(8);
                healthAfter = reader.IsDBNull(9) ? null : reader.GetDouble(9);
                medianGain = reader.IsDBNull(10) ? null : reader.GetDouble(10);
            }

            await using var activityCommand = connection.CreateCommand();
            activityCommand.CommandText = """
                SELECT (received_at AT TIME ZONE 'UTC')::date AS day, COUNT(*)::integer AS reports
                FROM runs AS r
                INNER JOIN installations AS i ON i.id = r.installation_id
                INNER JOIN reports_raw AS raw ON raw.id = r.report_id
                WHERE (@from_utc IS NULL OR r.started_at >= @from_utc)
                  AND (@to_utc IS NULL OR r.started_at < @to_utc)
                  AND (@app_version IS NULL OR r.app_version = @app_version)
                  AND (@hardware_class IS NULL OR
                       @hardware_class = COALESCE(r.cpu_vendor, 'other') || '/' || COALESCE(r.gpu_vendor, 'other') OR
                       @hardware_class = COALESCE(r.cpu_vendor, 'other'))
                  AND (@windows_build IS NULL OR r.windows_build = @windows_build OR r.windows_version = @windows_build)
                  AND (@mode IS NULL OR r.mode = @mode)
                GROUP BY day
                ORDER BY day
                """;
            AddText(activityCommand, "app_version", filter.AppVersion);
            AddText(activityCommand, "hardware_class", filter.HardwareClass);
            AddText(activityCommand, "windows_build", filter.WindowsBuild);
            AddText(activityCommand, "mode", filter.Mode);
            AddTimestamp(activityCommand, "from_utc", filter.From);
            AddTimestamp(activityCommand, "to_utc", filter.To);

            var activity = new List<DailyReportCount>();
            await using (var reader = await activityCommand.ExecuteReaderAsync(cancellationToken))
            {
                while (await reader.ReadAsync(cancellationToken))
                {
                    var date = DateOnly.FromDateTime(reader.GetDateTime(0));
                    activity.Add(new DailyReportCount(date, reader.GetInt32(1)));
                }
            }

            return new DashboardOverviewStatistics(
                totalReports,
                delayedReports,
                activePcs,
                runs7Days,
                runs30Days,
                appliedVerified,
                appliedUnverified,
                failedTweaks,
                healthBefore,
                healthAfter,
                medianGain,
                activity);
        }
        finally
        {
            if (openedHere)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static void AddTimestamp(System.Data.Common.DbCommand command, string name, DateTimeOffset? value) =>
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>(name, NpgsqlDbType.TimestampTz)
        {
            TypedValue = value?.ToUniversalTime()
        });

    private static void AddText(System.Data.Common.DbCommand command, string name, string? value) =>
        command.Parameters.Add(new NpgsqlParameter<string?>(name, NpgsqlDbType.Text)
        {
            TypedValue = string.IsNullOrWhiteSpace(value) ? null : value.Trim()
        });
}
