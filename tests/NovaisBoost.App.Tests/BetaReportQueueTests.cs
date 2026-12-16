using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class BetaReportQueueTests
{
    private const string Code = "fake-beta-queue-code";

    [Fact]
    public void QueueStoresOnlyRedactedReportWithoutInvitationCode()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = ConfigureConsent(fixture, "https://example.invalid/receiver");
        var report = CreateReport(app) with
        {
            ErrorsAndWarnings = new RunReportErrorsAndWarnings(
                [new RunReportError("stage", "MachineName: PRIVATE-HOST; qa@example.test; C:\\Users\\private-user\\secret.txt")],
                [], [])
        };

        Assert.True(BetaReportQueue.Enqueue(app, report));

        var path = Assert.Single(QueueFiles(app));
        var contents = File.ReadAllText(path);
        Assert.DoesNotContain(Code, contents, StringComparison.Ordinal);
        Assert.DoesNotContain("PRIVATE-HOST", contents, StringComparison.Ordinal);
        Assert.DoesNotContain("qa@example.test", contents, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(@"C:\Users\private-user\secret.txt", contents, StringComparison.OrdinalIgnoreCase);
        using var envelope = JsonDocument.Parse(contents);
        var queuedReport = envelope.RootElement.GetProperty("report");
        Assert.Equal(id, queuedReport.GetProperty("identification").GetProperty("installationId").GetString());
        Assert.Equal("PC beta", queuedReport.GetProperty("identification").GetProperty("pcName").GetString());
        Assert.True(queuedReport.GetProperty("consent").GetProperty("userConsentGiven").GetBoolean());
        Assert.Empty(queuedReport.GetProperty("consent").GetProperty("dataSent").EnumerateArray());
    }

    [Fact]
    public void SavingAnAppReportEnqueuesItOnlyAfterTheLocalFilesAreWritten()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        var reports = Path.Combine(app.DataDirectory, "relatorios");

        var files = RunReportFileStore.SaveForApp(app, CreateReport(app), reports,
            Path.Combine(fixture.Directory, "fallback-reports"));

        Assert.True(File.Exists(files.Json));
        Assert.Single(BetaReportQueue.LoadPending(app));
    }

    [Fact]
    public void DisabledConsentNeverCreatesQueueOrSendsAnything()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        new AppSettings(Beta: new BetaSettings(Endpoint: "https://example.invalid/receiver", Code: Code)).Save(fixture.Directory);

        Assert.False(BetaReportQueue.Enqueue(app, CreateReport(app)));
        Assert.Empty(BetaReportQueue.LoadPending(app));
        Assert.False(Directory.Exists(Path.Combine(app.DataDirectory, "beta", "fila")));
    }

    [Fact]
    public void QueueRemovesReportsAfterThirtyDays()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        var queued = Assert.Single(BetaReportQueue.LoadPending(app));

        Assert.Empty(BetaReportQueue.LoadPending(app, queued.QueuedAt.Add(BetaReportQueue.Retention)));
        Assert.False(File.Exists(queued.Path));
    }

    [Fact]
    public void QueueReadsPreviousSevenDayEnvelopeAsImmediatelyDue()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        var queuedAt = DateTimeOffset.Parse("2026-12-16T12:00:00Z", CultureInfo.InvariantCulture);
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app), queuedAt));
        var path = Assert.Single(QueueFiles(app));
        var envelope = JsonNode.Parse(File.ReadAllText(path))!;
        envelope["schemaVersion"] = 1;
        envelope.AsObject().Remove("attempts");
        envelope.AsObject().Remove("nextAttemptAt");
        File.WriteAllText(path, envelope.ToJsonString());

        var migrated = Assert.Single(BetaReportQueue.LoadPending(app, queuedAt));

        Assert.Equal(0, migrated.Attempts);
        Assert.Equal(queuedAt, migrated.NextAttemptAt);
    }

    [Fact]
    public void QueueRemovesReportsWithMissingRequiredSections()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        var path = Assert.Single(QueueFiles(app));
        var envelope = JsonNode.Parse(File.ReadAllText(path))!;
        envelope["report"]!["hardwareAndSystem"] = null;
        File.WriteAllText(path, envelope.ToJsonString());

        Assert.Empty(BetaReportQueue.LoadPending(app));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void QueueRejectsReportsWithFieldsOverTheSharedContractLimit()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        var invalid = CreateReport(app) with
        {
            ErrorsAndWarnings = new RunReportErrorsAndWarnings(
                [new RunReportError("stage", new string('x', RunReportValidator.MaximumTextLength + 1))], [], [])
        };

        Assert.False(BetaReportQueue.Enqueue(app, invalid));
        Assert.Empty(QueueFiles(app));
    }

    [Fact]
    public void QueueLoadDeletesReportsThatFailTheSharedContractValidator()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        var path = Assert.Single(QueueFiles(app));
        var envelope = JsonNode.Parse(File.ReadAllText(path))!;
        envelope["report"]!["identification"]!["pcName"] = "bad/name";
        File.WriteAllText(path, envelope.ToJsonString());

        Assert.Empty(BetaReportQueue.LoadPending(app));
        Assert.False(File.Exists(path));
    }

    [Fact]
    public void UpdatedLocalReportRefreshesItsQueuedCopy()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        var report = CreateReport(app);
        Assert.True(BetaReportQueue.Enqueue(app, report));
        var opinion = new RunReportTesterOpinion(5, "Ótimo");

        BetaReportQueue.UpdatePending(app, report with { TesterOpinion = opinion });

        Assert.Equal(opinion, Assert.Single(BetaReportQueue.LoadPending(app)).Report.TesterOpinion);
    }

    [Fact]
    public void ConnectionFailureAndTunnelStatusesUseTheServerOfflineResultAndFirstBackoff()
    {
        foreach (var status in new[] { 0, 502, 503, 530 })
        {
            using var fixture = new MenuFixture();
            var app = fixture.Create([]);
            var id = ConfigureConsent(fixture, "https://example.invalid/receiver");
            var now = DateTimeOffset.Parse("2026-12-16T12:00:00Z", CultureInfo.InvariantCulture);
            Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app), now));
            var queued = Assert.Single(BetaReportQueue.LoadPending(app, now));
            var prepared = Assert.IsType<PreparedBetaReport>(BetaReportClient.PrepareRequest(app.Settings, queued.Report));
            using var handler = status == 0
                ? new FixedHandler(_ => throw new HttpRequestException("offline"))
                : new FixedHandler(_ => Json((HttpStatusCode)status, "{\"error\":\"offline\"}"));

            var result = BetaReportQueue.SendQueued(app, queued, prepared, handler, now, TokenStore(fixture, id));

            Assert.False(result.Succeeded);
            Assert.Equal("server_offline", result.ErrorCode);
            var pending = Assert.Single(BetaReportQueue.LoadPending(app, now.AddMinutes(1)));
            Assert.Equal(1, pending.Attempts);
            Assert.Equal(now.AddMinutes(1), pending.NextAttemptAt);
            Assert.True(File.Exists(queued.Path));
        }
    }

    [Fact]
    public void RetryBackoffUsesTheConfiguredSequenceAndCapsAtOneDay()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = ConfigureConsent(fixture, "https://example.invalid/receiver");
        var now = DateTimeOffset.Parse("2026-12-16T12:00:00Z", CultureInfo.InvariantCulture);
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app), now));
        var store = TokenStore(fixture, id);

        for (var attempt = 1; attempt <= 7; attempt++)
        {
            var queued = Assert.Single(BetaReportQueue.LoadPending(app, now));
            var prepared = Assert.IsType<PreparedBetaReport>(BetaReportClient.PrepareRequest(app.Settings, queued.Report));
            using var handler = new FixedHandler(_ => Json(HttpStatusCode.ServiceUnavailable, "{}"));
            var result = BetaReportQueue.SendQueued(app, queued, prepared, handler, now, store);

            Assert.Equal("server_offline", result.ErrorCode);
            Assert.Equal(1, handler.Calls);
            var expectedDelay = BetaReportQueue.RetryDelays[Math.Min(attempt - 1, BetaReportQueue.RetryDelays.Length - 1)];
            var updated = Assert.Single(BetaReportQueue.LoadPending(app, now.Add(expectedDelay)));
            Assert.Equal(attempt, updated.Attempts);
            Assert.Equal(now.Add(expectedDelay), updated.NextAttemptAt);

            using var tooSoon = new FixedHandler(_ => throw new InvalidOperationException("must not be sent early"));
            var early = BetaReportQueue.SendQueued(app, updated, prepared, tooSoon, updated.NextAttemptAt.AddTicks(-1), store);
            Assert.Equal("retry_not_due", early.ErrorCode);
            Assert.Equal(0, tooSoon.Calls);
            now = updated.NextAttemptAt;
        }
    }

    [Fact]
    public void SuccessfulRetryRemovesTheQueueItem()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        var queued = Assert.Single(BetaReportQueue.LoadPending(app));
        var prepared = Assert.IsType<PreparedBetaReport>(BetaReportClient.PrepareRequest(app.Settings, queued.Report));
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Accepted, "{\"runId\":\"run-success\",\"duplicate\":false}"));

        var id = app.Settings.BetaOrDefault.InstallationId!;
        var result = BetaReportQueue.SendQueued(app, queued, prepared, handler, tokenStore: TokenStore(fixture, id));

        Assert.True(result.Succeeded);
        Assert.False(File.Exists(queued.Path));
        Assert.Empty(BetaReportQueue.LoadPending(app));
    }

    [Fact]
    public async Task DecliningReviewKeepsTheItemAndMakesNoNetworkCall()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        var queued = Assert.Single(BetaReportQueue.LoadPending(app));
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Accepted, "{\"runId\":\"run-background\",\"duplicate\":false}"));

        await BetaReportQueue.RetryPendingAsync(app, (_, _) => Task.FromResult(false), handler,
            tokenStore: TokenStore(fixture, app.Settings.BetaOrDefault.InstallationId!));

        Assert.Equal(0, handler.Calls);
        Assert.True(File.Exists(queued.Path));
    }

    [Fact]
    public async Task StartupReviewReturnsWithoutWaitingForNetwork()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        using var handler = new BlockingHandler();
        var id = app.Settings.BetaOrDefault.InstallationId!;

        await BetaReportQueue.RetryPendingAsync(app, (summary, json) =>
        {
            Assert.Contains("PC beta", summary, StringComparison.Ordinal);
            Assert.Contains("example.invalid", summary, StringComparison.Ordinal);
            using var payload = JsonDocument.Parse(json);
            Assert.True(payload.RootElement.TryGetProperty("identification", out _));
            return Task.FromResult(true);
        }, handler, tokenStore: TokenStore(fixture, id)).WaitAsync(TimeSpan.FromSeconds(2));
        await handler.RequestStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Single(QueueFiles(app));

        handler.Complete(Json(HttpStatusCode.Accepted, "{\"runId\":\"run-background\",\"duplicate\":false}"));
        await WaitUntilAsync(() => QueueFiles(app).Length == 0);
        Assert.Empty(BetaReportQueue.LoadPending(app));
    }

    [Fact]
    public void SendPendingNowWaitsForTheSendAndReturnsTheRunId()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Accepted, "{\"runId\":\"run-now\",\"duplicate\":false}"));

        var results = BetaReportQueue.SendPendingNow(app, (_, _) => Task.FromResult(true), handler,
            tokenStore: TokenStore(fixture, app.Settings.BetaOrDefault.InstallationId!));

        var result = Assert.Single(results);
        Assert.True(result.Succeeded);
        Assert.Equal("run-now", result.RunId);
        Assert.Equal(1, handler.Calls);
        Assert.Empty(QueueFiles(app));
    }

    [Fact]
    public void SendPendingNowFailureKeepsTheReportQueued()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.ServiceUnavailable, "{\"error\":\"offline\"}"));

        var result = Assert.Single(BetaReportQueue.SendPendingNow(app, (_, _) => Task.FromResult(true), handler,
            tokenStore: TokenStore(fixture, app.Settings.BetaOrDefault.InstallationId!)));

        Assert.False(result.Succeeded);
        Assert.Equal("server_offline", result.ErrorCode);
        Assert.Single(QueueFiles(app));
    }

    [Fact]
    public void OfferAfterRunIsSilentWithoutAnInvitationAndMakesNoNetworkCall()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Accepted, "{\"runId\":\"run-auto\",\"duplicate\":false}"));

        var output = ConsoleReviewTests.Draw(_ => BetaReportQueue.OfferAfterRun(app, handler), app, "", width: 200);

        Assert.Equal(0, handler.Calls);
        Assert.DoesNotContain("beta", output, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OfferAfterRunSaysWhyTheReportStaysLocalWhenConsentIsMissing()
    {
        using var fixture = new MenuFixture();
        new AppSettings(Beta: new BetaSettings("PC beta", Guid.NewGuid().ToString("D"),
            Endpoint: "https://example.invalid/receiver", Code: Code)).Save(fixture.Directory);
        var app = fixture.Create([]);
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Created, "{\"ok\":true}"));

        var output = ConsoleReviewTests.Draw(_ => BetaReportQueue.OfferAfterRun(app, handler), app, "", width: 400);

        Assert.Equal(0, handler.Calls);
        Assert.Contains(Strings.T("beta.status.state.consentNotAsked"), output, StringComparison.Ordinal);
    }

    [Fact]
    public void OfferAfterRunSendsAutomaticallyOnceConsentWasGiven()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Accepted, "{\"runId\":\"run-auto\",\"duplicate\":false}"));

        var output = ConsoleReviewTests.Draw(_ => BetaReportQueue.OfferAfterRun(app, handler,
            TokenStore(fixture, app.Settings.BetaOrDefault.InstallationId!)), app, "", width: 400);

        Assert.Equal(1, handler.Calls);
        Assert.Contains("run-auto", output, StringComparison.Ordinal);
        Assert.DoesNotContain("docs.google.com", output, StringComparison.Ordinal);
        Assert.Empty(QueueFiles(app));
    }

    [Fact]
    public void OfflineMessageIsNeutralAndDisplayedOnOneLine()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        using var handler = new FixedHandler(_ => throw new HttpRequestException("offline"));

        var output = ConsoleReviewTests.Draw(_ => BetaReportQueue.OfferAfterRun(app, handler, TokenStore(fixture, id)), app, "", width: 300);

        Assert.Contains(Strings.T("beta.server.offline"), output, StringComparison.Ordinal);
        Assert.DoesNotContain("failed", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sending", output, StringComparison.OrdinalIgnoreCase);
        Assert.Single(output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void BuiltInReceiverIsReadFromAssemblyMetadataAndAskedOnce()
    {
        var builtIn = BuiltInBeta.Read([
            new System.Reflection.AssemblyMetadataAttribute("NovaisServerUrl", "https://example.invalid/receiver"),
            new System.Reflection.AssemblyMetadataAttribute("NovaisBetaCode", Code)]);
        Assert.NotNull(builtIn);
        Assert.Null(BuiltInBeta.Read([new System.Reflection.AssemblyMetadataAttribute("NovaisServerUrl", "https://example.invalid/receiver")]));

        using var fixture = new MenuFixture();
        new AppSettings(Beta: new BetaSettings("PC beta", Guid.NewGuid().ToString("D"))).Save(fixture.Directory);
        var app = fixture.Create([]);
        Assert.True(BuiltInBeta.Apply(app, builtIn));
        Assert.True(FirstRun.NeedsBetaConsent(app.Settings));
        Assert.True(FirstRun.OfferBeta(app, redirected: false, askConsent: () => true));
        Assert.Equal(BetaReadinessState.Ready, BetaReadiness.Check(app.Settings));
        Assert.False(FirstRun.NeedsBetaConsent(app.Settings));
        Assert.False(BuiltInBeta.Apply(app, builtIn));
    }

    private static string ConfigureConsent(MenuFixture fixture, string endpoint)
    {
        var id = Guid.NewGuid().ToString("D");
        new AppSettings(Beta: new BetaSettings("PC beta", id, Enabled: true, Prompted: true,
            Endpoint: endpoint, Code: Code, ConsentEndpoint: endpoint)).Save(fixture.Directory);
        return id;
    }

    private static BetaInstallationTokenStore TokenStore(MenuFixture fixture, string id)
    {
        var store = new BetaInstallationTokenStore(Path.Combine(fixture.Directory, "beta-token.dat"), new TestProtector());
        store.Save(new BetaInstallationToken("https://example.invalid/receiver", id, "fake-installation-token"));
        return store;
    }

    private static RunReport CreateReport(AppServices app) => RunReportFactory.Create(app,
        DateTimeOffset.UtcNow.AddMinutes(-10),
        TimeSpan.FromSeconds(1), RunReportMode.Simulation);

    private static string[] QueueFiles(AppServices app) =>
        Directory.Exists(Path.Combine(app.DataDirectory, "beta", "fila"))
            ? Directory.GetFiles(Path.Combine(app.DataDirectory, "beta", "fila"), "*.json")
            : [];

    private static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private static async Task WaitUntilAsync(Func<bool> predicate)
    {
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (!predicate() && DateTime.UtcNow < deadline)
            await Task.Delay(20);
        Assert.True(predicate(), "The background retry did not remove the successful queue item.");
    }

    private sealed class FixedHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Send(request);

        private Task<HttpResponseMessage> Send(HttpRequestMessage request)
        {
            Calls++;
            return Task.FromResult(responseFactory(request));
        }
    }

    private sealed class BlockingHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource<HttpResponseMessage> _response = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource RequestStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestStarted.TrySetResult();
            return await _response.Task.WaitAsync(cancellationToken);
        }

        public void Complete(HttpResponseMessage response) => _response.TrySetResult(response);
    }

    private sealed class TestProtector : NovaisBoost.App.Telemetry.IUserDataProtector
    {
        public byte[] Protect(ReadOnlySpan<byte> data) => Transform(data);
        public byte[] Unprotect(ReadOnlySpan<byte> data) => Transform(data);

        private static byte[] Transform(ReadOnlySpan<byte> data)
        {
            var protectedData = data.ToArray();
            for (var index = 0; index < protectedData.Length; index++)
                protectedData[index] ^= 0xA5;
            return protectedData;
        }
    }
}
