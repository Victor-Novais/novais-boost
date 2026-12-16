using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using NovaisBoost.Server.Data;
using Testcontainers.PostgreSql;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class PostgresSchemaTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async Task InitializeAsync() => await _postgres.StartAsync();

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    [Fact]
    public async Task InitialMigrationCreatesSectionSixSchemaWithUtcAndJsonbColumns()
    {
        var options = new DbContextOptionsBuilder<NovaisBoostDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        await using var database = new NovaisBoostDbContext(options);
        var migrationIds = database.Database.GetMigrations().ToArray();
        Assert.True(migrationIds.Length >= 2);
        var migrator = database.GetService<IMigrator>();
        await migrator.MigrateAsync(migrationIds[0]);
        Assert.Collection(await database.Database.GetAppliedMigrationsAsync(), migration => Assert.Equal(migrationIds[0], migration));
        database.BetaCodes.Add(new BetaCodeRecord
        {
            Id = Guid.NewGuid(),
            CodeHash = "incremental-migration-check",
            Label = "before-upgrade",
            CreatedAt = DateTimeOffset.UtcNow
        });
        await database.SaveChangesAsync();
        await migrator.MigrateAsync();
        await database.Database.MigrateAsync();
        Assert.Equal(migrationIds, await database.Database.GetAppliedMigrationsAsync());

        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            SELECT table_name, column_name, data_type
            FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name <> '__EFMigrationsHistory'
            ORDER BY table_name, ordinal_position
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var columns = new List<(string Table, string Column, string Type)>();
        while (await reader.ReadAsync())
        {
            columns.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }

        await reader.DisposeAsync();

        var expectedTables = new[]
        {
            "admin_auth_sessions", "admin_login_challenges", "admin_users", "alerts", "audit_log", "beta_codes", "community_results", "error_reports", "installations",
            "reports_raw", "run_errors", "run_metrics", "run_problems", "run_repairs", "run_tweaks", "runs",
            "server_sessions", "settings"
        };
        Assert.Equal(expectedTables.Order(), columns.Select(column => column.Table).Distinct().Order());
        var expectedViews = new[] { "mv_tweak_stats", "mv_rule_stats", "mv_version_stats", "mv_hw_stats" };
        await using var viewsCommand = new NpgsqlCommand(
            "SELECT matviewname FROM pg_matviews WHERE schemaname = 'public' ORDER BY matviewname",
            connection);
        await using var viewsReader = await viewsCommand.ExecuteReaderAsync();
        var actualViews = new List<string>();
        while (await viewsReader.ReadAsync())
        {
            actualViews.Add(viewsReader.GetString(0));
        }

        await viewsReader.DisposeAsync();
        Assert.Equal(expectedViews.Order(), actualViews.Order());
        Assert.Contains(columns, column => column is ("reports_raw", "body", "jsonb"));
        Assert.Contains(columns, column => column is ("reports_raw", "received_at", "timestamp with time zone"));
        Assert.Contains(columns, column => column is ("installations", "token_hash", "text"));
        Assert.Contains(columns, column => column is ("admin_auth_sessions", "token_hash", "text"));
        Assert.Contains(columns, column => column is ("admin_login_challenges", "token_hash", "text"));
        Assert.Contains(columns, column => column is ("admin_users", "last_totp_step", "bigint"));
        Assert.DoesNotContain(columns, column => column.Column.Contains("ip", StringComparison.OrdinalIgnoreCase));

        var now = DateTimeOffset.UtcNow;
        var installationId = Guid.NewGuid();
        var reportId = Guid.NewGuid();
        var runId = Guid.NewGuid();
        database.Installations.Add(new InstallationRecord
        {
            Id = installationId,
            PcName = "demo-pc",
            TokenHash = "hmac-test-hash",
            FirstSeen = now,
            LastSeen = now,
            AppVersion = "0.1.0",
            HwClass = "amd/nvidia",
            WindowsBuild = "26100",
            Suspect = false
        });
        database.ReportsRaw.Add(new RawReportRecord
        {
            Id = reportId,
            InstallationId = installationId,
            ReceivedAt = now,
            Sha256 = "schema-migration-test",
            SchemaVersion = 1,
            Body = "{}",
            ProjectedAt = now
        });
        database.Runs.Add(new RunRecord
        {
            Id = runId,
            ReportId = reportId,
            InstallationId = installationId,
            StartedAt = now,
            DurationMs = 1_000,
            Mode = "apply",
            AppVersion = "0.1.0",
            CpuVendor = "amd",
            GpuVendor = "nvidia",
            Complete = true
        });
        database.RunTweaks.Add(new RunTweakRecord
        {
            Id = Guid.NewGuid(),
            RunId = runId,
            TweakId = "game-mode",
            Name = "Game Mode",
            Planned = true,
            Status = "failed",
            RequiresReboot = false
        });
        database.RunProblems.Add(new RunProblemRecord
        {
            Id = Guid.NewGuid(),
            RunId = runId,
            Phase = "after",
            RuleId = "SY-01",
            Severity = "warning",
            Title = "Test rule",
            State = "continuing"
        });
        await database.SaveChangesAsync();
        await MaterializedStatsViews.RefreshAsync(database);
        Assert.Equal(1, await database.Installations.CountAsync());

        await using var statsCommand = new NpgsqlCommand(
            "SELECT executions, failures, installations FROM mv_tweak_stats WHERE tweak_id = 'game-mode' AND status = 'failed'",
            connection);
        await using var statsReader = await statsCommand.ExecuteReaderAsync();
        Assert.True(await statsReader.ReadAsync());
        Assert.Equal(1L, statsReader.GetInt64(0));
        Assert.Equal(1L, statsReader.GetInt64(1));
        Assert.Equal(1L, statsReader.GetInt64(2));
        await statsReader.DisposeAsync();

        var expiredInstallationId = Guid.NewGuid();
        var expiredReportId = Guid.NewGuid();
        var expiredRunId = Guid.NewGuid();
        var expiredAt = now.AddMonths(-13);
        database.Installations.Add(new InstallationRecord
        {
            Id = expiredInstallationId,
            PcName = "expired-pc",
            TokenHash = "expired-hash",
            FirstSeen = expiredAt,
            LastSeen = expiredAt,
            AppVersion = "0.1.0",
            HwClass = "other/other",
            Suspect = false
        });
        database.ReportsRaw.Add(new RawReportRecord
        {
            Id = expiredReportId,
            InstallationId = expiredInstallationId,
            ReceivedAt = expiredAt,
            Sha256 = "expired-report-test",
            SchemaVersion = 1,
            Body = "{}",
            ProjectedAt = expiredAt
        });
        database.Runs.Add(new RunRecord
        {
            Id = expiredRunId,
            ReportId = expiredReportId,
            InstallationId = expiredInstallationId,
            StartedAt = expiredAt,
            DurationMs = 1_000,
            Mode = "apply",
            AppVersion = "0.1.0",
            Complete = true
        });
        database.ErrorReports.Add(new ErrorReportRecord
        {
            Id = Guid.NewGuid(),
            InstallationId = expiredInstallationId,
            ReceivedAt = expiredAt,
            AppVersion = "0.1.0",
            WindowsBuild = "26100",
            Type = "TestError",
            Message = "expired",
            StackSignature = "expired-signature",
            Body = "{}"
        });
        database.CommunityResults.Add(new CommunityResultRecord
        {
            Id = Guid.NewGuid(),
            InstallationId = expiredInstallationId,
            ReceivedAt = expiredAt,
            Cpu = "Test CPU",
            Gpu = "Test GPU",
            RamGb = 16,
            RamMts = 3200,
            WindowsBuild = "26100",
            Month = "2025-11",
            Tweak = "game-mode",
            Group = "test",
            Game = "CS2",
            Verdict = "WithinNoise",
            AverageFpsChange = 0,
            OnePercentLowChange = 0,
            CiLowPercent = -1,
            CiHighPercent = 1,
            AppVersion = "0.1.0",
            HwClass = "other/other"
        });
        await database.SaveChangesAsync();

        var retention = await RetentionService.RunOnceAsync(database, now);
        Assert.Equal(RetentionService.DefaultRetentionMonths, retention.RetentionMonths);
        Assert.Equal(1, retention.RawReportsDeleted);
        Assert.Equal(1, retention.ErrorReportsDeleted);
        Assert.Equal(1, retention.CommunityResultsDeleted);
        Assert.Equal(1, retention.InstallationsDeleted);
        Assert.Equal(1, await database.Runs.CountAsync());
        Assert.Equal(1, await database.ReportsRaw.CountAsync());
        var retentionAudit = await database.AuditLog.SingleAsync(row => row.Action == "retention.run");
        Assert.DoesNotContain(expiredInstallationId.ToString(), retentionAudit.Details, StringComparison.Ordinal);
    }
}
