using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.TestHost;
using NovaisBoost.Server.Api.Data;
using NovaisBoost.Server.Api.Installations;
using NovaisBoost.Server.Api.Webhooks;
using NovaisBoost.Server.Data;
using Testcontainers.PostgreSql;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class AlertEvaluatorTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly DateTimeOffset _initialTime = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var database = CreateDatabase();
        await database.Database.MigrateAsync();
    }

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    [Fact]
    public async Task EverySectionNineRuleOpensUpdatesAndClosesAndWebhookFailureKeepsTheAlert()
    {
        await using var database = CreateDatabase();
        var clock = new MutableTimeProvider(_initialTime);
        var notifier = new RecordingWebhookNotifier { FailFirstRequest = true };
        var fixture = await SeedAsync(database);
        var evaluator = new AlertEvaluator(database, clock, notifier, NullLogger<AlertEvaluator>.Instance);

        await evaluator.EvaluateOnceAsync();

        var opened = await database.Alerts.AsNoTracking().Where(alert => alert.ResolvedAt == null).ToArrayAsync();
        Assert.Equal(11, opened.Length);
        Assert.Equal(
            [
                "error_spike", "gain_negative", "installation_suspect", "new_error_signature", "rule_persistent",
                "rule_suspect", "server_backup_stale", "server_disk", "tweak_failure_multi_pc", "tweak_unverified", "version_regression"
            ],
            opened.Select(alert => alert.Kind).Order(StringComparer.Ordinal).ToArray());
        Assert.All(opened, alert => Assert.Equal(_initialTime, alert.OpenedAt));
        Assert.Equal(11, notifier.Calls.Count);
        Assert.Contains(notifier.Calls, call => call.Alert.Kind == "tweak_failure_multi_pc");

        using (var details = JsonDocument.Parse(opened.Single(alert => alert.Kind == "tweak_failure_multi_pc").Details))
        {
            Assert.Equal(2, details.RootElement.GetProperty("evidence").GetProperty("installations").GetInt32());
            Assert.False(string.IsNullOrWhiteSpace(details.RootElement.GetProperty("suggestedAction").GetString()));
        }

        database.ChangeTracker.Clear();
        clock.Set(_initialTime.AddMinutes(5));
        (await database.Settings.SingleAsync(row => row.Key == "disk_usage_percent")).Value = "92";
        await database.SaveChangesAsync();
        await evaluator.EvaluateOnceAsync();

        var updated = await database.Alerts.AsNoTracking().Where(alert => alert.ResolvedAt == null).ToArrayAsync();
        Assert.Equal(11, updated.Length);
        Assert.Equal(opened.Select(alert => alert.Id).Order(), updated.Select(alert => alert.Id).Order());
        Assert.All(updated, alert => Assert.Equal(_initialTime.AddMinutes(5), alert.LastSeenAt));
        Assert.Equal(11, notifier.Calls.Count);
        using (var diskDetails = JsonDocument.Parse(updated.Single(alert => alert.Kind == "server_disk").Details))
        {
            Assert.Equal(92, diskDetails.RootElement.GetProperty("evidence").GetProperty("usagePercent").GetDouble());
        }

        await RemoveAllConditionsAsync(database, fixture, clock.GetUtcNow());
        database.ChangeTracker.Clear();
        clock.Set(_initialTime.AddMinutes(10));
        await evaluator.EvaluateOnceAsync();

        var closed = await database.Alerts.AsNoTracking().ToArrayAsync();
        Assert.Equal(11, closed.Length);
        Assert.All(closed, alert => Assert.Equal(_initialTime.AddMinutes(10), alert.ResolvedAt));
        Assert.Equal(11, notifier.Calls.Count);
    }

    [Fact]
    public async Task RepeatedInvalidSchemasAndRateLimitsOpenAnInstallationAlertThatExpiresAfterSevenDays()
    {
        var clock = new MutableTimeProvider(_initialTime);
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Database"] = _postgres.GetConnectionString(),
                ["Database:MigrateOnStartup"] = "true"
            }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
                var alertJob = services.FirstOrDefault(descriptor =>
                    descriptor.ServiceType == typeof(IHostedService) && descriptor.ImplementationType == typeof(AlertEvaluationJob));
                if (alertJob is not null)
                {
                    services.Remove(alertJob);
                }
            });
        });
        using var client = factory.CreateClient();
        var invalidSchemaInstallationId = Guid.NewGuid();
        var rateLimitedInstallationId = Guid.NewGuid();
        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
        database.Installations.AddRange(NewInstallation(invalidSchemaInstallationId), NewInstallation(rateLimitedInstallationId));
        await database.SaveChangesAsync();
        var risks = scope.ServiceProvider.GetRequiredService<IInstallationRiskStore>();

        for (var index = 0; index < 3; index++)
        {
            await risks.RecordInvalidSchemaAsync(invalidSchemaInstallationId, clock.GetUtcNow(), CancellationToken.None);
        }
        await risks.MarkRateLimitedAsync(rateLimitedInstallationId, clock.GetUtcNow(), CancellationToken.None);

        database.ChangeTracker.Clear();
        var flagged = await database.Installations.AsNoTracking().Where(row => row.Suspect).ToArrayAsync();
        Assert.Equal(2, flagged.Length);
        Assert.Contains(flagged, row => row.Id == invalidSchemaInstallationId && row.InvalidSchemaCount == 3);
        Assert.Contains(flagged, row => row.Id == rateLimitedInstallationId && row.SuspectMarkedAt == _initialTime);

        var evaluator = scope.ServiceProvider.GetRequiredService<AlertEvaluator>();
        await evaluator.EvaluateOnceAsync();
        Assert.Equal(2, await database.Alerts.CountAsync(alert => alert.ResolvedAt == null));

        clock.Set(_initialTime.AddDays(8));
        database.ChangeTracker.Clear();
        await evaluator.EvaluateOnceAsync();
        Assert.Equal(0, await database.Alerts.CountAsync(alert => alert.ResolvedAt == null));
        Assert.All(await database.Installations.AsNoTracking().ToArrayAsync(), row => Assert.False(row.Suspect));
    }

    private NovaisBoostDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<NovaisBoostDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;
        return new NovaisBoostDbContext(options);
    }

    private async Task<Fixture> SeedAsync(NovaisBoostDbContext database)
    {
        var installations = new[]
        {
            NewInstallation(Guid.Parse("10000000-0000-0000-0000-000000000001")),
            NewInstallation(Guid.Parse("10000000-0000-0000-0000-000000000002")),
            NewInstallation(Guid.Parse("10000000-0000-0000-0000-000000000003"), suspect: true)
        };
        database.Installations.AddRange(installations);
        var executionIds = new List<Guid>();
        var regressionIds = new List<Guid>();
        var multiPcIds = new List<Guid>();
        var suspectRuns = new List<Guid>();
        var gainRuns = new List<Guid>();
        var errorRuns = new List<Guid>();
        Guid newErrorReportId;

        for (var index = 0; index < 10; index++)
        {
            var runId = AddRun(database, installations[0].Id, _initialTime.AddMinutes(-index), "1.0.0", opinion: null);
            AddTweak(database, runId, "unverified-tweak", index < 3 ? "appliedUnverified" : "appliedVerified");
            executionIds.Add(runId);
        }

        for (var index = 0; index < 10; index++)
        {
            var previousRun = AddRun(database, installations[0].Id, _initialTime.AddDays(-2).AddMinutes(-index), "1.0.0", opinion: null);
            AddTweak(database, previousRun, "regression-tweak", "appliedVerified");

            var currentRun = AddRun(database, installations[0].Id, _initialTime.AddMinutes(-30 - index), "1.1.0", opinion: null);
            var currentStatus = index < 2 ? "failed" : "appliedVerified";
            AddTweak(database, currentRun, "regression-tweak", currentStatus);
            if (currentStatus == "failed") regressionIds.Add(currentRun);
        }

        for (var index = 0; index < 10; index++)
        {
            var runId = AddRun(database, installations[0].Id, _initialTime.AddDays(-3).AddMinutes(-index), "1.0.0", opinion: null);
            AddProblem(database, runId, "persistent-rule", "before", "continuing");
            AddProblem(database, runId, "persistent-rule", "after", index < 8 ? "continuing" : "resolved");
        }

        for (var index = 0; index < 5; index++)
        {
            var runId = AddRun(database, installations[0].Id, _initialTime.AddDays(-4).AddMinutes(-index), "1.0.0", opinion: 5);
            AddProblem(database, runId, "suspect-rule", "before", "continuing");
            suspectRuns.Add(runId);
        }

        for (var index = 0; index < 5; index++)
        {
            var runId = AddRun(database, installations[0].Id, _initialTime.AddDays(-5).AddMinutes(-index), "1.0.0", opinion: null,
                cpuVendor: "intel", gpuVendor: "nvidia", gainCiLow: -2, gainCiHigh: -0.5);
            gainRuns.Add(runId);
        }

        for (var index = 0; index < 2; index++)
        {
            var runId = AddRun(database, installations[index].Id, _initialTime.AddMinutes(-2 - index), "1.0.0", opinion: null);
            AddTweak(database, runId, "multi-pc-tweak", "failed");
            multiPcIds.Add(runId);
        }

        for (var index = 0; index < 7; index++)
        {
            var runId = AddRun(database, installations[0].Id, _initialTime.AddDays(-7).AddHours(index * 20), "1.0.0", opinion: null);
            database.RunErrors.Add(NewRunError(runId, "spike-signature"));
            errorRuns.Add(runId);
        }

        for (var index = 0; index < 4; index++)
        {
            var runId = AddRun(database, installations[0].Id, _initialTime.AddHours(-20 + index * 5), "1.0.0", opinion: null);
            database.RunErrors.Add(NewRunError(runId, "spike-signature"));
            errorRuns.Add(runId);
        }

        newErrorReportId = Guid.NewGuid();
        database.ErrorReports.Add(new ErrorReportRecord
        {
            Id = newErrorReportId,
            InstallationId = installations[0].Id,
            ReceivedAt = _initialTime.AddHours(-2),
            AppVersion = "1.1.0",
            WindowsBuild = "26100",
            Type = "IOException",
            Message = "redigido",
            StackSignature = "new-signature",
            Body = "{}"
        });
        database.ErrorReports.Add(new ErrorReportRecord
        {
            Id = Guid.NewGuid(),
            InstallationId = installations[0].Id,
            ReceivedAt = _initialTime.AddHours(-10),
            AppVersion = "1.1.0",
            WindowsBuild = "26100",
            Type = "IOException",
            Message = "redigido",
            StackSignature = "spike-signature",
            Body = "{}"
        });

        database.ServerSessions.Add(new ServerSessionRecord
        {
            Id = Guid.NewGuid(),
            StartedAt = _initialTime.AddDays(-10),
            StoppedAt = _initialTime.AddDays(-9),
            Label = "field-test",
            BackupOk = false
        });
        database.Settings.AddRange(
            new SettingRecord { Key = "disk_usage_percent", Value = "90" },
            new SettingRecord { Key = WebhookSettings.EncryptedUrlSettingKey, Value = JsonSerializer.Serialize("encrypted-test-url") });
        await database.SaveChangesAsync();
        return new Fixture(executionIds, regressionIds, multiPcIds, suspectRuns, gainRuns, errorRuns, newErrorReportId,
            installations[2].Id);
    }

    private async Task RemoveAllConditionsAsync(NovaisBoostDbContext database, Fixture fixture, DateTimeOffset now)
    {
        var tweakIds = fixture.ExecutionRunIds.Concat(fixture.RegressionRunIds).Concat(fixture.MultiPcRunIds).ToArray();
        var tweaks = await database.RunTweaks.Where(tweak => tweakIds.Contains(tweak.RunId)).ToArrayAsync();
        foreach (var tweak in tweaks)
        {
            tweak.Status = "appliedVerified";
        }

        foreach (var problem in await database.RunProblems.Where(problem => problem.RuleId == "persistent-rule" && problem.Phase == "after").ToArrayAsync())
        {
            problem.State = "resolved";
        }

        foreach (var runId in fixture.SuspectRunIds)
        {
            AddTweak(database, runId, "suspect-rule", "appliedVerified");
        }

        foreach (var run in await database.Runs.Where(run => fixture.GainRunIds.Contains(run.Id)).ToArrayAsync())
        {
            run.GainCiHigh = 0.5;
        }

        (await database.Installations.SingleAsync(row => row.Id == fixture.SuspectInstallationId)).Suspect = false;
        database.ServerSessions.Add(new ServerSessionRecord
        {
            Id = Guid.NewGuid(),
            StartedAt = now,
            StoppedAt = now,
            Label = "field-test",
            BackupOk = true
        });

        foreach (var run in await database.Runs.Where(run => fixture.ErrorRunIds.Contains(run.Id)).ToArrayAsync())
        {
            run.StartedAt = _initialTime.AddDays(-2);
        }

        var newError = await database.ErrorReports.SingleAsync(error => error.Id == fixture.NewErrorReportId);
        newError.ReceivedAt = _initialTime.AddDays(-2);
        var spikeReport = await database.ErrorReports.SingleAsync(error => error.StackSignature == "spike-signature");
        spikeReport.ReceivedAt = _initialTime.AddDays(-2);
        (await database.Settings.SingleAsync(row => row.Key == "disk_usage_percent")).Value = "85";
        await database.SaveChangesAsync();
    }

    private static Guid AddRun(NovaisBoostDbContext database, Guid installationId, DateTimeOffset startedAt, string appVersion,
        int? opinion, string cpuVendor = "amd", string gpuVendor = "nvidia", double? gainCiLow = null, double? gainCiHigh = null)
    {
        var runId = Guid.NewGuid();
        var reportId = Guid.NewGuid();
        database.ReportsRaw.Add(new RawReportRecord
        {
            Id = reportId,
            InstallationId = installationId,
            ReceivedAt = startedAt,
            Sha256 = Guid.NewGuid().ToString("N"),
            SchemaVersion = 1,
            Body = "{}",
            ProjectedAt = startedAt
        });
        database.Runs.Add(new RunRecord
        {
            Id = runId,
            ReportId = reportId,
            InstallationId = installationId,
            StartedAt = startedAt,
            DurationMs = 1_000,
            Mode = "apply",
            AppVersion = appVersion,
            CpuVendor = cpuVendor,
            GpuVendor = gpuVendor,
            GainCiLow = gainCiLow,
            GainCiHigh = gainCiHigh,
            OpinionRating = opinion,
            Complete = true
        });
        return runId;
    }

    private static void AddTweak(NovaisBoostDbContext database, Guid runId, string tweakId, string status) =>
        database.RunTweaks.Add(new RunTweakRecord
        {
            Id = Guid.NewGuid(),
            RunId = runId,
            TweakId = tweakId,
            Name = tweakId,
            Planned = true,
            Status = status
        });

    private static void AddProblem(NovaisBoostDbContext database, Guid runId, string ruleId, string phase, string state) =>
        database.RunProblems.Add(new RunProblemRecord
        {
            Id = Guid.NewGuid(),
            RunId = runId,
            RuleId = ruleId,
            Phase = phase,
            Severity = "warning",
            Title = ruleId,
            State = state
        });

    private static RunErrorRecord NewRunError(Guid runId, string signature) => new()
    {
        Id = Guid.NewGuid(),
        RunId = runId,
        Stage = "apply",
        Type = "IOException",
        Message = "redigido",
        Signature = signature
    };

    private static InstallationRecord NewInstallation(Guid id, bool suspect = false) => new()
    {
        Id = id,
        PcName = $"fixture-{id:N}",
        TokenHash = Guid.NewGuid().ToString("N"),
        FirstSeen = DateTimeOffset.UtcNow,
        LastSeen = DateTimeOffset.UtcNow,
        AppVersion = "1.0.0",
        HwClass = "amd/nvidia",
        Suspect = suspect
    };

    private sealed record Fixture(IReadOnlyList<Guid> ExecutionRunIds, IReadOnlyList<Guid> RegressionRunIds,
        IReadOnlyList<Guid> MultiPcRunIds, IReadOnlyList<Guid> SuspectRunIds, IReadOnlyList<Guid> GainRunIds,
        IReadOnlyList<Guid> ErrorRunIds, Guid NewErrorReportId, Guid SuspectInstallationId);

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Set(DateTimeOffset value) => _now = value;
    }

    private sealed class RecordingWebhookNotifier : IWebhookNotifier
    {
        public List<(AlertRecord Alert, string ProtectedUrl)> Calls { get; } = [];
        public bool FailFirstRequest { get; init; }

        public Task<bool> NotifyAsync(AlertRecord alert, string protectedUrl, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Calls.Add((alert, protectedUrl));
            if (FailFirstRequest && Calls.Count == 1)
            {
                throw new HttpRequestException("fixture transport failure");
            }

            return Task.FromResult(true);
        }
    }
}
