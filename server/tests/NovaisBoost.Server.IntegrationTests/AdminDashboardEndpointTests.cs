using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Server.Api.Security;
using NovaisBoost.Server.Data;
using Testcontainers.PostgreSql;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class AdminDashboardEndpointTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly DateTimeOffset _now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private string _cookie = string.Empty;
    private Guid _runId;
    private Guid _installationId;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = _postgres.GetConnectionString(),
                ["Database:MigrateOnStartup"] = "true"
            }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(new FixedTimeProvider(_now));
            });
        });
        _client = _factory.CreateClient();
        await SeedAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task AdminDashboardQueriesReturnRealRowsAndRequireAnAdminSession()
    {
        using (var anonymous = await _client.GetAsync("/api/overview"))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        }

        using var overviewResponse = await SendWithSessionAsync($"/api/overview?from=2026-12-16&to=2026-12-16");
        Assert.Equal(HttpStatusCode.OK, overviewResponse.StatusCode);
        var overview = await overviewResponse.Content.ReadFromJsonAsync<JsonElement>();
        var statistics = overview.GetProperty("statistics");
        Assert.Equal(1, statistics.GetProperty("totalReports").GetInt64());
        Assert.Equal(1, statistics.GetProperty("delayedReports").GetInt64());
        Assert.Equal(1, statistics.GetProperty("activePcs").GetInt64());
        Assert.Equal(1, statistics.GetProperty("failedTweaks").GetInt64());
        Assert.Equal(1, statistics.GetProperty("activity")[0].GetProperty("reports").GetInt32());

        using var runsResponse = await SendWithSessionAsync("/api/runs?from=2026-12-16&to=2026-12-16&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, runsResponse.StatusCode);
        var runs = await runsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, runs.GetProperty("totalCount").GetInt64());
        Assert.Equal(_runId, runs.GetProperty("items")[0].GetProperty("id").GetGuid());
        Assert.Equal("operator-test-pc", runs.GetProperty("items")[0].GetProperty("pcName").GetString());
        Assert.Null(runs.GetProperty("nextCursor").GetString());

        using var detailResponse = await SendWithSessionAsync($"/api/runs/{_runId}");
        Assert.Equal(HttpStatusCode.OK, detailResponse.StatusCode);
        var detail = await detailResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("operator-test-pc", detail.GetProperty("run").GetProperty("pcName").GetString());
        Assert.Equal("[redigido]", detail.GetProperty("report").GetProperty("identification").GetProperty("pcName").GetString());

        using var rawResponse = await SendWithSessionAsync($"/api/runs/{_runId}/raw");
        Assert.Equal(HttpStatusCode.OK, rawResponse.StatusCode);
        var raw = await rawResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, raw.GetProperty("schemaVersion").GetInt32());

        using var installationsResponse = await SendWithSessionAsync("/api/installations?from=2026-12-16&to=2026-12-16");
        Assert.Equal(HttpStatusCode.OK, installationsResponse.StatusCode);
        var installations = await installationsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, installations.GetProperty("totalCount").GetInt32());
        Assert.Equal(_installationId, installations.GetProperty("items")[0].GetProperty("id").GetGuid());
        Assert.Equal("operator-test-pc", installations.GetProperty("items")[0].GetProperty("pcName").GetString());

        using var installationSearch = await SendWithSessionAsync("/api/installations?q=Ryzen");
        Assert.Equal(HttpStatusCode.OK, installationSearch.StatusCode);
        var searchedInstallations = await installationSearch.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, searchedInstallations.GetProperty("totalCount").GetInt32());

        using var hardwareFilteredRuns = await SendWithSessionAsync("/api/runs?hw=amd%2Fnvidia&version=0.1.0-test");
        Assert.Equal(HttpStatusCode.OK, hardwareFilteredRuns.StatusCode);
        Assert.Equal(1, (await hardwareFilteredRuns.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("totalCount").GetInt64());

        using var installationResponse = await SendWithSessionAsync($"/api/installations/{_installationId}");
        Assert.Equal(HttpStatusCode.OK, installationResponse.StatusCode);
        using var filterResponse = await SendWithSessionAsync("/api/filter-options");
        Assert.Equal(HttpStatusCode.OK, filterResponse.StatusCode);
        var options = await filterResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("0.1.0-test", options.GetProperty("versions").EnumerateArray().Select(item => item.GetString()));
    }

    [Fact]
    public async Task AdminDashboardFiltersPagesAndNotFoundResponsesAreValidated()
    {
        using var badMode = await SendWithSessionAsync("/api/overview?mode=invalid");
        Assert.Equal(HttpStatusCode.BadRequest, badMode.StatusCode);
        using var reversedRange = await SendWithSessionAsync("/api/overview?from=2026-12-17&to=2026-12-16");
        Assert.Equal(HttpStatusCode.BadRequest, reversedRange.StatusCode);
        using var maxDate = await SendWithSessionAsync("/api/overview?to=9999-12-31");
        Assert.Equal(HttpStatusCode.BadRequest, maxDate.StatusCode);
        using var excessiveFilter = await SendWithSessionAsync($"/api/runs?version={new string('x', 65)}");
        Assert.Equal(HttpStatusCode.BadRequest, excessiveFilter.StatusCode);
        using var excessiveSearch = await SendWithSessionAsync($"/api/runs?q={new string('x', 101)}");
        Assert.Equal(HttpStatusCode.BadRequest, excessiveSearch.StatusCode);
        using var invalidCursor = await SendWithSessionAsync("/api/runs?cursor=not-a-valid-cursor");
        Assert.Equal(HttpStatusCode.BadRequest, invalidCursor.StatusCode);
        using var excessivePageSize = await SendWithSessionAsync("/api/runs?pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, excessivePageSize.StatusCode);
        using var invalidPage = await SendWithSessionAsync("/api/installations?page=-1");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        using var excessiveInstallationPage = await SendWithSessionAsync("/api/installations?pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, excessiveInstallationPage.StatusCode);

        using var missingRun = await SendWithSessionAsync($"/api/runs/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingRun.StatusCode);
        using var missingRaw = await SendWithSessionAsync($"/api/runs/{Guid.NewGuid()}/raw");
        Assert.Equal(HttpStatusCode.NotFound, missingRaw.StatusCode);
        using var missingInstallation = await SendWithSessionAsync($"/api/installations/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingInstallation.StatusCode);

        using var emptyOverviewResponse = await SendWithSessionAsync("/api/overview?from=2020-01-01&to=2020-01-02");
        Assert.Equal(HttpStatusCode.OK, emptyOverviewResponse.StatusCode);
        var emptyOverview = await emptyOverviewResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, emptyOverview.GetProperty("statistics").GetProperty("totalReports").GetInt64());
        Assert.True(emptyOverview.GetProperty("statistics").GetProperty("averageHealthBefore").ValueKind == JsonValueKind.Null);
        Assert.Empty(emptyOverview.GetProperty("statistics").GetProperty("activity").EnumerateArray());

        using var emptyInstallationsResponse = await SendWithSessionAsync("/api/installations?version=unmatched");
        Assert.Equal(HttpStatusCode.OK, emptyInstallationsResponse.StatusCode);
        var emptyInstallations = await emptyInstallationsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, emptyInstallations.GetProperty("totalCount").GetInt32());
    }

    private async Task SeedAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
        _installationId = Guid.NewGuid();
        _runId = Guid.NewGuid();
        var reportId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var sessionToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        database.AdminUsers.Add(new AdminUserRecord
        {
            Id = adminId,
            Email = "dashboard@example.invalid",
            PasswordHash = "not-used",
            CreatedAt = _now
        });
        database.AdminAuthSessions.Add(new AdminAuthSessionRecord
        {
            Id = Guid.NewGuid(),
            AdminId = adminId,
            TokenHash = AdminSessionSecurity.HashToken(sessionToken),
            CreatedAt = _now,
            ExpiresAt = _now.AddHours(1)
        });
        database.Installations.Add(new InstallationRecord
        {
            Id = _installationId,
            PcName = "operator-test-pc",
            TokenHash = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)),
            FirstSeen = _now.AddDays(-3),
            LastSeen = _now,
            AppVersion = "0.1.0-test",
            HwClass = "amd/nvidia",
            WindowsBuild = "26100",
            Suspect = false
        });
        database.ReportsRaw.Add(new RawReportRecord
        {
            Id = reportId,
            InstallationId = _installationId,
            ReceivedAt = _now.AddMinutes(5),
            Sha256 = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)),
            SchemaVersion = 1,
            Body = """{"schemaVersion":1,"identification":{"pcName":"[redigido]"}}""",
            ProjectedAt = _now.AddMinutes(5)
        });
        database.Runs.Add(new RunRecord
        {
            Id = _runId,
            ReportId = reportId,
            InstallationId = _installationId,
            StartedAt = _now,
            DurationMs = 120_000,
            Mode = "apply",
            Level = "safe",
            AppVersion = "0.1.0-test",
            WindowsVersion = "Windows 11",
            WindowsBuild = "26100",
            Cpu = "AMD Ryzen test",
            CpuVendor = "amd",
            Gpu = "NVIDIA RTX test",
            GpuVendor = "nvidia",
            HealthBefore = 70,
            HealthAfter = 80,
            GainIndex = 1.2,
            Complete = true
        });
        database.RunTweaks.Add(new RunTweakRecord
        {
            Id = Guid.NewGuid(),
            RunId = _runId,
            TweakId = "test-tweak",
            Name = "Teste",
            Planned = true,
            Status = "failed",
            RequiresReboot = false
        });
        await database.SaveChangesAsync();
        _cookie = $"{AdminSessionSecurity.CookieName}={sessionToken}";
    }

    private async Task<HttpResponseMessage> SendWithSessionAsync(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", _cookie);
        return await _client.SendAsync(request);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
