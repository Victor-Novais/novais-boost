using System.Diagnostics;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NovaisBoost.Server.Api.Security;
using NovaisBoost.Server.Data;
using Testcontainers.PostgreSql;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class RunDashboardQueryPerformanceTests : IAsyncLifetime
{
    private const int RunCount = 10_000;
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly Guid _installationId = Guid.NewGuid();
    private DbContextOptions<NovaisBoostDbContext> _options = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _sessionCookie = string.Empty;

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

        await using var tweakCommand = new NpgsqlCommand(SeedTweaksSql, connection);
        tweakCommand.Parameters.AddWithValue("run_count", RunCount);
        Assert.Equal(RunCount, await tweakCommand.ExecuteNonQueryAsync());

        var adminId = Guid.NewGuid();
        var sessionToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        await using (var authDatabase = new NovaisBoostDbContext(_options))
        {
            authDatabase.AdminUsers.Add(new AdminUserRecord { Id = adminId, Email = "performance@example.invalid", PasswordHash = "unused", CreatedAt = now });
            authDatabase.AdminAuthSessions.Add(new AdminAuthSessionRecord
            {
                Id = Guid.NewGuid(), AdminId = adminId, TokenHash = AdminSessionSecurity.HashToken(sessionToken), CreatedAt = now, ExpiresAt = now.AddHours(1)
            });
            await authDatabase.SaveChangesAsync();
        }
        _sessionCookie = $"{AdminSessionSecurity.CookieName}={sessionToken}";
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = _postgres.GetConnectionString()
            }));
        });
        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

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

        using var firstResponse = await GetTweaksAsync();
        var responseBody = await firstResponse.Content.ReadAsStringAsync();
        Assert.True(firstResponse.StatusCode == System.Net.HttpStatusCode.OK,
            $"Expected /api/tweaks to succeed; received {(int)firstResponse.StatusCode} {firstResponse.StatusCode}: {responseBody[..Math.Min(responseBody.Length, 3000)]}");
        var firstPayload = await firstResponse.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var summary = Assert.Single(firstPayload.GetProperty("items").EnumerateArray());
        Assert.Equal(RunCount, summary.GetProperty("executions").GetInt32());

        var endpointDurations = new List<double>(30);
        for (var sample = 0; sample < 30; sample++)
        {
            var stopwatch = Stopwatch.StartNew();
            using var response = await GetTweaksAsync();
            stopwatch.Stop();
            Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
            endpointDurations.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        endpointDurations.Sort();
        var endpointP95 = endpointDurations[(int)Math.Ceiling(endpointDurations.Count * 0.95) - 1];
        Assert.True(endpointP95 < 300, $"GET /api/tweaks p95 was {endpointP95:F1} ms with 10k runs; expected < 300 ms.");
    }

    private Task<HttpResponseMessage> GetTweaksAsync()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/tweaks");
        request.Headers.Add("Cookie", _sessionCookie);
        return _client.SendAsync(request);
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

    private const string SeedTweaksSql = """
        WITH generated AS (
            SELECT value,
                   (substr(md5('run-' || value::text), 1, 8) || '-' ||
                    substr(md5('run-' || value::text), 9, 4) || '-' ||
                    substr(md5('run-' || value::text), 13, 4) || '-' ||
                    substr(md5('run-' || value::text), 17, 4) || '-' ||
                    substr(md5('run-' || value::text), 21, 12))::uuid AS run_id,
                   (substr(md5('tweak-' || value::text), 1, 8) || '-' ||
                    substr(md5('tweak-' || value::text), 9, 4) || '-' ||
                    substr(md5('tweak-' || value::text), 13, 4) || '-' ||
                    substr(md5('tweak-' || value::text), 17, 4) || '-' ||
                    substr(md5('tweak-' || value::text), 21, 12))::uuid AS tweak_row_id
            FROM generate_series(1, @run_count) AS sequence(value)
        )
        INSERT INTO run_tweaks (id, run_id, tweak_id, name, planned, status, requires_reboot)
        SELECT tweak_row_id, run_id, 'performance-tweak', 'Performance tweak', TRUE,
               CASE WHEN value % 5 = 0 THEN 'failed' ELSE 'appliedVerified' END, FALSE
        FROM generated
        """;
}
