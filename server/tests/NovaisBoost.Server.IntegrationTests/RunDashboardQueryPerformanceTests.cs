using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NovaisBoost.Server.Data;
using Testcontainers.PostgreSql;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class RunDashboardQueryPerformanceTests : IAsyncLifetime
{
    private const int RunCount = 10_000;
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly Guid _installationId = Guid.NewGuid();
    private DbContextOptions<NovaisBoostDbContext> _options = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _options = new DbContextOptionsBuilder<NovaisBoostDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;
        await using var database = new NovaisBoostDbContext(_options);
        await database.Database.MigrateAsync();
        var now = DateTimeOffset.UtcNow;
        database.Installations.Add(new InstallationRecord
        {
            Id = _installationId,
            PcName = "Performance Fixture",
            TokenHash = "performance-fixture-token-hash",
            FirstSeen = now,
            LastSeen = now,
            AppVersion = "0.1.0",
            HwClass = "amd/nvidia",
            Suspect = false
        });
        await database.SaveChangesAsync();

        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(SeedSql, connection);
        command.Parameters.AddWithValue("installation_id", _installationId);
        command.Parameters.AddWithValue("started_at", now);
        command.Parameters.AddWithValue("run_count", RunCount);
        Assert.Equal(RunCount, await command.ExecuteNonQueryAsync());
    }

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    [Fact]
    public async Task CursorQueriesPageTenThousandRunsWithP95BelowThreeHundredMilliseconds()
    {
        await using var database = new NovaisBoostDbContext(_options);
        var firstPage = await RunDashboardQueries.GetPageAsync(database, new RunQueryFilter(), cursor: null, pageSize: 50);
        Assert.Equal(50, firstPage.Items.Count);
        Assert.NotNull(firstPage.NextCursor);

        var secondPage = await RunDashboardQueries.GetPageAsync(database, new RunQueryFilter(), firstPage.NextCursor, pageSize: 50);
        Assert.Equal(50, secondPage.Items.Count);
        Assert.DoesNotContain(firstPage.Items.Select(row => row.Id), row => secondPage.Items.Any(item => item.Id == row));
        Assert.True(firstPage.Items[^1].StartedAt >= secondPage.Items[0].StartedAt);

        var filtered = await RunDashboardQueries.GetPageAsync(
            database,
            new RunQueryFilter(AppVersion: "0.1.0", HardwareClass: "amd/nvidia", Search: "Performance"),
            cursor: null,
            pageSize: 20);
        Assert.Equal(20, filtered.Items.Count);
        Assert.All(filtered.Items, row => Assert.Equal("Performance Fixture", row.PcName));

        var durations = new List<double>(30);
        for (var sample = 0; sample < 30; sample++)
        {
            var stopwatch = Stopwatch.StartNew();
            await RunDashboardQueries.GetPageAsync(database, new RunQueryFilter(), cursor: null, pageSize: 50);
            stopwatch.Stop();
            durations.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        durations.Sort();
        var p95 = durations[(int)Math.Ceiling(durations.Count * 0.95) - 1];
        Assert.True(p95 < 300, $"10k-row cursor query p95 was {p95:F1} ms; expected < 300 ms.");
    }

    private const string SeedSql = """
        WITH generated AS (
            SELECT value,
                   (substr(md5('report-' || value::text), 1, 8) || '-' ||
                    substr(md5('report-' || value::text), 9, 4) || '-' ||
                    substr(md5('report-' || value::text), 13, 4) || '-' ||
                    substr(md5('report-' || value::text), 17, 4) || '-' ||
                    substr(md5('report-' || value::text), 21, 12))::uuid AS report_id,
                   (substr(md5('run-' || value::text), 1, 8) || '-' ||
                    substr(md5('run-' || value::text), 9, 4) || '-' ||
                    substr(md5('run-' || value::text), 13, 4) || '-' ||
                    substr(md5('run-' || value::text), 17, 4) || '-' ||
                    substr(md5('run-' || value::text), 21, 12))::uuid AS run_id
            FROM generate_series(1, @run_count) AS sequence(value)
        ), inserted_reports AS (
            INSERT INTO reports_raw (id, installation_id, received_at, sha256, schema_version, body, projected_at)
            SELECT report_id, @installation_id, @started_at - ((value - 1) / 100) * interval '1 second',
                   'performance-' || value::text, 1, '{}'::jsonb,
                   @started_at - ((value - 1) / 100) * interval '1 second'
            FROM generated
            RETURNING id
        )
        INSERT INTO runs (id, report_id, installation_id, started_at, duration_ms, mode, level, app_version,
                          windows_build, cpu_vendor, gpu_vendor, health_before, health_after, gain_index, complete)
        SELECT generated.run_id, generated.report_id, @installation_id,
               @started_at - ((generated.value - 1) / 100) * interval '1 second',
               1000, 'apply', 'competitive', '0.1.0', '26100', 'amd', 'nvidia', 80, 90, 1.25, TRUE
        FROM generated
        INNER JOIN inserted_reports ON inserted_reports.id = generated.report_id
        """;
}
