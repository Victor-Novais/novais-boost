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
    public void QueueRemovesReportsAfterSevenDays()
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
    public void OfflineOrServerFailureKeepsTheQueueItemForRetry()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        var queued = Assert.Single(BetaReportQueue.LoadPending(app));
        var prepared = Assert.IsType<PreparedBetaReport>(BetaReportClient.PrepareRequest(app.Settings, queued.Report));

        using var offline = new FixedHandler(_ => throw new HttpRequestException("offline"));
        var offlineResult = BetaReportQueue.SendQueued(app, queued, prepared, offline);
        Assert.False(offlineResult.Succeeded);
        Assert.Equal("transport_failed", offlineResult.ErrorCode);
        Assert.True(File.Exists(queued.Path));

        using var unavailable = new FixedHandler(_ => Json(HttpStatusCode.ServiceUnavailable, "{\"error\":\"offline\"}"));
        var serverResult = BetaReportQueue.SendQueued(app, queued, prepared, unavailable);
        Assert.False(serverResult.Succeeded);
        Assert.Equal("receiver_rejected", serverResult.ErrorCode);
        Assert.True(File.Exists(queued.Path));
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
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Created,
            "{\"ok\":true,\"documentUrl\":\"https://docs.google.com/document/d/fake/edit\",\"runId\":\"run-success\"}"));

        var result = BetaReportQueue.SendQueued(app, queued, prepared, handler);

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
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Created, "{\"ok\":true}"));

        await BetaReportQueue.RetryPendingAsync(app, (_, _) => Task.FromResult(false), handler);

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

        await BetaReportQueue.RetryPendingAsync(app, (summary, json) =>
        {
            Assert.Contains("PC beta", summary, StringComparison.Ordinal);
            Assert.Contains("example.invalid", summary, StringComparison.Ordinal);
            using var payload = JsonDocument.Parse(json);
            Assert.Equal("report", payload.RootElement.GetProperty("action").GetString());
            return Task.FromResult(true);
        }, handler).WaitAsync(TimeSpan.FromSeconds(2));
        await handler.RequestStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Single(QueueFiles(app));

        handler.Complete(Json(HttpStatusCode.Created, "{\"ok\":true,\"documentUrl\":null,\"runId\":\"run-background\"}"));
        await WaitUntilAsync(() => QueueFiles(app).Length == 0);
        Assert.Empty(BetaReportQueue.LoadPending(app));
    }

    [Fact]
    public void SendPendingNowWaitsForTheSendAndReturnsTheDocumentLink()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver");
        Assert.True(BetaReportQueue.Enqueue(app, CreateReport(app)));
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Created,
            "{\"ok\":true,\"documentUrl\":\"https://docs.google.com/document/d/fake/edit\",\"runId\":\"run-now\"}"));

        var results = BetaReportQueue.SendPendingNow(app, (_, _) => Task.FromResult(true), handler);

        var result = Assert.Single(results);
        Assert.True(result.Succeeded);
        Assert.Equal("https://docs.google.com/document/d/fake/edit", result.DocumentUrl);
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

        var result = Assert.Single(BetaReportQueue.SendPendingNow(app, (_, _) => Task.FromResult(true), handler));

        Assert.False(result.Succeeded);
        Assert.Single(QueueFiles(app));
    }

    [Fact]
    public void OfferAfterRunIsSilentWithoutAnInvitationAndMakesNoNetworkCall()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Created, "{\"ok\":true}"));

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
        using var handler = new FixedHandler(_ => Json(HttpStatusCode.Created,
            "{\"ok\":true,\"documentUrl\":\"https://docs.google.com/document/d/auto/edit\",\"runId\":\"run-auto\"}"));

        var output = ConsoleReviewTests.Draw(_ => BetaReportQueue.OfferAfterRun(app, handler), app, "", width: 400);

        Assert.Equal(1, handler.Calls);
        Assert.Contains("https://docs.google.com/document/d/auto/edit", output, StringComparison.Ordinal);
        Assert.Empty(QueueFiles(app));
    }

    [Fact]
    public void BuiltInReceiverIsReadFromAssemblyMetadataAndAskedOnce()
    {
        var builtIn = BuiltInBeta.Read([
            new System.Reflection.AssemblyMetadataAttribute("NovaisBetaEndpoint", "https://example.invalid/receiver"),
            new System.Reflection.AssemblyMetadataAttribute("NovaisBetaCode", Code)]);
        Assert.NotNull(builtIn);
        Assert.Null(BuiltInBeta.Read([new System.Reflection.AssemblyMetadataAttribute("NovaisBetaEndpoint", "https://example.invalid/receiver")]));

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
}
