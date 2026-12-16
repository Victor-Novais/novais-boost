using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NovaisBoost.Server.Api.Data;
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
    private string _csrf = string.Empty;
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
                ["Database:MigrateOnStartup"] = "true",
                ["Webhook:EncryptionKey"] = Convert.ToBase64String(Enumerable.Range(0, 32).Select(value => (byte)value).ToArray())
            }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(new FixedTimeProvider(_now));
                var alertJob = services.FirstOrDefault(descriptor =>
                    descriptor.ServiceType == typeof(IHostedService) && descriptor.ImplementationType == typeof(AlertEvaluationJob));
                if (alertJob is not null)
                {
                    services.Remove(alertJob);
                }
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

    [Fact]
    public async Task AdminStateShowsTheActiveSessionAndTheLatestCompletedBackupSeparately()
    {
        var activeSessionId = Guid.NewGuid();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
            database.ServerSessions.AddRange(
                new ServerSessionRecord
                {
                    Id = Guid.NewGuid(),
                    StartedAt = _now.AddDays(-3),
                    StoppedAt = _now.AddDays(-2),
                    Label = "completed",
                    BackupOk = true
                },
                new ServerSessionRecord
                {
                    Id = activeSessionId,
                    StartedAt = _now.AddMinutes(-10),
                    Label = "active",
                    BackupOk = false
                });
            await database.SaveChangesAsync();
        }

        using var activeResponse = await SendWithSessionAsync("/api/admin/state");
        Assert.Equal(HttpStatusCode.OK, activeResponse.StatusCode);
        var activeState = await activeResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(activeState.GetProperty("sessionActive").GetBoolean());
        Assert.Equal(_now.AddMinutes(-10), activeState.GetProperty("sessionStartedAt").GetDateTimeOffset());
        Assert.True(activeState.GetProperty("latestBackupOk").GetBoolean());

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
            var activeSession = await database.ServerSessions.SingleAsync(row => row.Id == activeSessionId);
            activeSession.StoppedAt = _now;
            activeSession.BackupOk = false;
            await database.SaveChangesAsync();
        }

        using var stoppedResponse = await SendWithSessionAsync("/api/admin/state");
        var stoppedState = await stoppedResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(stoppedState.GetProperty("sessionActive").GetBoolean());
        Assert.True(stoppedState.GetProperty("sessionStartedAt").ValueKind == JsonValueKind.Null);
        Assert.False(stoppedState.GetProperty("latestBackupOk").GetBoolean());
    }

    [Fact]
    public async Task AnalysisEndpointsReturnGroupedEvidenceAndPreserveGlobalFilters()
    {
        using var tweaksResponse = await SendWithSessionAsync("/api/tweaks?from=2026-12-16&to=2026-12-16&version=0.1.0-test");
        await AssertOkAsync(tweaksResponse);
        var tweaks = await tweaksResponse.Content.ReadFromJsonAsync<JsonElement>();
        var tweak = Assert.Single(tweaks.GetProperty("items").EnumerateArray());
        Assert.Equal("test-tweak", tweak.GetProperty("tweakId").GetString());
        Assert.Equal(1, tweak.GetProperty("failed").GetInt32());
        Assert.Equal(100, tweak.GetProperty("failureRatePercent").GetDouble());

        using var tweakDetailResponse = await SendWithSessionAsync("/api/tweaks/test-tweak?from=2026-12-16&to=2026-12-16");
        await AssertOkAsync(tweakDetailResponse);
        var tweakDetail = await tweakDetailResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Teste", tweakDetail.GetProperty("name").GetString());
        Assert.Equal("amd/nvidia", tweakDetail.GetProperty("failuresByHardware")[0].GetProperty("hardwareClass").GetString());
        Assert.Equal("26100", tweakDetail.GetProperty("failuresByWindows")[0].GetProperty("windowsBuild").GetString());

        using var diagnosticsResponse = await SendWithSessionAsync("/api/diagnostics?from=2026-12-16&to=2026-12-16");
        await AssertOkAsync(diagnosticsResponse);
        var diagnostics = await diagnosticsResponse.Content.ReadFromJsonAsync<JsonElement>();
        var diagnostic = Assert.Single(diagnostics.GetProperty("items").EnumerateArray());
        Assert.Equal("gpu-driver", diagnostic.GetProperty("ruleId").GetString());
        Assert.Equal(1, diagnostic.GetProperty("triggeredBefore").GetInt32());
        Assert.Equal(1, diagnostic.GetProperty("resolved").GetInt32());
        Assert.Equal(100, diagnostic.GetProperty("resolutionPercent").GetDouble());
        Assert.Equal(1, diagnostic.GetProperty("suspectCount").GetInt32());

        using var gainResponse = await SendWithSessionAsync("/api/gain?from=2026-12-16&to=2026-12-16");
        await AssertOkAsync(gainResponse);
        var gain = await gainResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, gain.GetProperty("runs")[0].GetProperty("count").GetInt32());
        Assert.Equal("grupo-grafico", gain.GetProperty("community")[0].GetProperty("group").GetString());
        Assert.Equal(0, gain.GetProperty("abWithoutProvenGain").GetInt32());

        using var errorsResponse = await SendWithSessionAsync("/api/errors?from=2026-12-16&to=2026-12-16");
        await AssertOkAsync(errorsResponse);
        var errors = await errorsResponse.Content.ReadFromJsonAsync<JsonElement>();
        var error = Assert.Single(errors.GetProperty("items").EnumerateArray());
        Assert.Equal("sig-test", error.GetProperty("signature").GetString());
        Assert.Equal(1, error.GetProperty("installations").GetInt32());

        using var versionsResponse = await SendWithSessionAsync("/api/versions?from=2026-12-16&to=2026-12-16");
        await AssertOkAsync(versionsResponse);
        var versions = await versionsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(versions.GetProperty("versions").EnumerateArray());
        Assert.Equal(JsonValueKind.Null, versions.GetProperty("latestDifference").ValueKind);

        using var findingsResponse = await SendWithSessionAsync("/api/audit/findings?severity=high");
        await AssertOkAsync(findingsResponse);
        var findings = await findingsResponse.Content.ReadFromJsonAsync<JsonElement>();
        var finding = Assert.Single(findings.GetProperty("items").EnumerateArray());
        Assert.Equal("tweak_failure_multi_pc", finding.GetProperty("kind").GetString());
        Assert.Equal("Reproduzir o ajuste no laboratório e abrir um BUG se a falha for confirmada.", finding.GetProperty("suggestedAction").GetString());

        using var unauthenticatedExport = await _client.GetAsync("/api/audit/export");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticatedExport.StatusCode);
        using var exportResponse = await SendWithSessionAsync("/api/audit/export");
        await AssertOkAsync(exportResponse);
        var fieldExportText = await exportResponse.Content.ReadAsStringAsync();
        using var fieldExportDocument = JsonDocument.Parse(fieldExportText);
        var fieldExport = fieldExportDocument.RootElement;
        Assert.Equal(1, fieldExport.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("novais-server-field-audit", fieldExport.GetProperty("source").GetString());
        Assert.Equal(2, fieldExport.GetProperty("openFindingCount").GetInt32());
        Assert.DoesNotContain(_installationId.ToString("D"), fieldExportText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("operator-test-pc", fieldExportText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AdminMutationsAreAuthenticatedValidatedAndAuditedWithoutPersistingSecrets()
    {
        using var unauthenticated = await _client.PostAsJsonAsync("/api/admin/beta-codes", new { label = "sem sessão" });
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
        using var missingCsrf = await SendAdminAsync(HttpMethod.Post, "/api/admin/beta-codes", new { label = "sem csrf" }, includeCsrf: false);
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrf.StatusCode);

        using var initialRetentionResponse = await SendWithSessionAsync("/api/admin/retention");
        var initialRetention = await initialRetentionResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(12, initialRetention.GetProperty("months").GetInt32());
        using var badRetention = await SendAdminAsync(HttpMethod.Put, "/api/admin/retention", new { months = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, badRetention.StatusCode);
        using var retentionResponse = await SendAdminAsync(HttpMethod.Put, "/api/admin/retention", new { months = 18 });
        Assert.Equal(HttpStatusCode.OK, retentionResponse.StatusCode);

        using var webhookInvalid = await SendAdminAsync(HttpMethod.Put, "/api/admin/webhook", new { url = "http://127.0.0.1/admin" });
        Assert.Equal(HttpStatusCode.BadRequest, webhookInvalid.StatusCode);
        var rejectedWebhookUrls = new[]
        {
            "https://discord.com:8443/api/webhooks/123456/example-secret-token",
            "https://discord.com/api/webhooks/123456/example-secret-token?redirect=https://attacker.invalid",
            "https://discord.com/api/webhooks/123456/example-secret-token/extra",
            "https://discord.com/api//webhooks/123456/example-secret-token",
            "https://discord.com/api/webhooks/123456/short",
            "https://user@discord.com/api/webhooks/123456/example-secret-token",
            "https://api.telegram.org/bot123456:short/sendMessage",
            "https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage/extra",
            "https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage",
            "https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=123&text=extra",
        };
        foreach (var rejectedUrl in rejectedWebhookUrls)
        {
            using var invalidWebhook = await SendAdminAsync(HttpMethod.Put, "/api/admin/webhook", new { url = rejectedUrl });
            Assert.Equal(HttpStatusCode.BadRequest, invalidWebhook.StatusCode);
        }

        const string webhookUrl = "https://discord.com/api/webhooks/123456/example-secret-token";
        using var webhookResponse = await SendAdminAsync(HttpMethod.Put, "/api/admin/webhook", new { url = webhookUrl });
        Assert.Equal(HttpStatusCode.OK, webhookResponse.StatusCode);
        var webhookStatus = await webhookResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(webhookStatus.GetProperty("configured").GetBoolean());
        Assert.False(webhookStatus.TryGetProperty("url", out _));
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
            var protectedValue = JsonSerializer.Deserialize<string>((await database.Settings.SingleAsync(row => row.Key == "webhook_url_enc")).Value);
            Assert.NotNull(protectedValue);
            Assert.DoesNotContain(webhookUrl, protectedValue, StringComparison.Ordinal);
            var key = Convert.ToBase64String(Enumerable.Range(0, 32).Select(value => (byte)value).ToArray());
            Assert.Equal(webhookUrl, Encoding.UTF8.GetString(TotpSecretProtector.Unprotect(protectedValue!, key)));
        }
        using var telegramWebhook = await SendAdminAsync(HttpMethod.Put, "/api/admin/webhook", new { url = "https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=@novais_alertas" });
        Assert.Equal(HttpStatusCode.OK, telegramWebhook.StatusCode);

        using var createdCodeResponse = await SendAdminAsync(HttpMethod.Post, "/api/admin/beta-codes", new { label = "campo" });
        Assert.Equal(HttpStatusCode.Created, createdCodeResponse.StatusCode);
        var createdCode = await createdCodeResponse.Content.ReadFromJsonAsync<JsonElement>();
        var codeId = createdCode.GetProperty("id").GetGuid();
        var plaintextCode = createdCode.GetProperty("code").GetString()!;
        Assert.Equal(43, plaintextCode.Length);
        using var codesResponse = await SendWithSessionAsync("/api/admin/beta-codes");
        var codes = await codesResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.DoesNotContain(codes.GetProperty("items").EnumerateArray(), row => row.TryGetProperty("code", out _));

        using var revokeCode = await SendAdminAsync(HttpMethod.Post, $"/api/admin/beta-codes/{codeId:D}/revoke", new { });
        Assert.Equal(HttpStatusCode.NoContent, revokeCode.StatusCode);
        using var revokeInstallation = await SendAdminAsync(HttpMethod.Post, $"/api/admin/installations/{_installationId:D}/revoke", new { });
        Assert.Equal(HttpStatusCode.NoContent, revokeInstallation.StatusCode);
        using var auditResponse = await SendWithSessionAsync("/api/admin/audit-log?pageSize=100");
        var audit = await auditResponse.Content.ReadFromJsonAsync<JsonElement>();
        var actions = audit.GetProperty("items").EnumerateArray().Select(row => row.GetProperty("action").GetString()).ToArray();
        Assert.Contains("retention.configure", actions);
        Assert.Contains("webhook.configure", actions);
        Assert.Contains("beta_code.create", actions);
        Assert.Contains("beta_code.revoke", actions);
        Assert.Contains("installation.revoke", actions);
        var auditBody = await auditResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain(plaintextCode, auditBody, StringComparison.Ordinal);

        using var deleteInstallation = await SendAdminAsync(HttpMethod.Delete, $"/api/admin/installations/{_installationId:D}");
        Assert.Equal(HttpStatusCode.NoContent, deleteInstallation.StatusCode);
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
            Assert.False(await database.Installations.AnyAsync(row => row.Id == _installationId));
            Assert.True(await database.AuditLog.AnyAsync(row => row.Action == "installation.delete" && row.Target == _installationId.ToString("D")));
            Assert.False(await database.ReportsRaw.AnyAsync(row => row.InstallationId == _installationId));
        }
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
        database.RunProblems.Add(new RunProblemRecord
        {
            Id = Guid.NewGuid(), RunId = _runId, Phase = "before", RuleId = "gpu-driver", Severity = "warning", Title = "Driver", State = "continuing"
        });
        database.RunProblems.Add(new RunProblemRecord
        {
            Id = Guid.NewGuid(), RunId = _runId, Phase = "after", RuleId = "gpu-driver", Severity = "warning", Title = "Driver", State = "resolved"
        });
        database.RunErrors.Add(new RunErrorRecord
        {
            Id = Guid.NewGuid(), RunId = _runId, Stage = "apply", Type = "IOException", Message = "redigido", Signature = "sig-test"
        });
        database.CommunityResults.Add(new CommunityResultRecord
        {
            Id = Guid.NewGuid(), InstallationId = _installationId, ReceivedAt = _now.AddMinutes(6), Cpu = "AMD", Gpu = "NVIDIA",
            RamGb = 32, RamMts = 6000, WindowsBuild = "26100", Month = "2026-12", Tweak = "test-tweak", Group = "grupo-grafico",
            Game = "Jogo teste", Verdict = "Better", AverageFpsChange = 3, OnePercentLowChange = 2, CiLowPercent = 0.5,
            CiHighPercent = 4, AppVersion = "0.1.0-test", HwClass = "amd/nvidia"
        });
        database.Alerts.Add(new AlertRecord
        {
            Id = Guid.NewGuid(), Kind = "tweak_failure_multi_pc", Key = "test-tweak", Severity = "high", OpenedAt = _now,
            LastSeenAt = _now, Details = "{\"evidence\":{\"installations\":2},\"suggestedAction\":\"Reproduzir o ajuste no laboratório e abrir um BUG se a falha for confirmada.\"}"
        });
        database.Alerts.Add(new AlertRecord
        {
            Id = Guid.NewGuid(), Kind = "rule_suspect", Key = "gpu-driver", Severity = "medium", OpenedAt = _now,
            LastSeenAt = _now, Details = "{}"
        });
        await database.SaveChangesAsync();
        _cookie = $"{AdminSessionSecurity.CookieName}={sessionToken}";
        _csrf = AdminSessionSecurity.CreateCsrfToken(sessionToken);
    }

    private async Task<HttpResponseMessage> SendWithSessionAsync(string path)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", _cookie);
        return await _client.SendAsync(request);
    }

    private static async Task AssertOkAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK,
            $"Expected {response.RequestMessage?.RequestUri?.PathAndQuery} to succeed; received {(int)response.StatusCode} {response.StatusCode}: {body[..Math.Min(body.Length, 3000)]}");
    }

    private Task<HttpResponseMessage> SendAdminAsync(HttpMethod method, string path, object? body = null, bool includeCsrf = true)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("Cookie", _cookie);
        if (includeCsrf) request.Headers.Add(AdminSessionSecurity.CsrfHeaderName, _csrf);
        if (body is not null) request.Content = JsonContent.Create(body);
        return _client.SendAsync(request);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
