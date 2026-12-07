using System.Net;
using System.Net.Http;
using System.Globalization;
using System.Text;
using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class BetaReportClientTests
{
    private const string Code = "fake-beta-code-55";

    [Fact]
    public void NoConsentMeansTheReportNeverReachesTheTransport()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        new AppSettings(Beta: new BetaSettings(Endpoint: "https://example.invalid/receiver", Code: Code)).Save(fixture.Directory);
        using var handler = new RecordingHandler(Json(HttpStatusCode.Created, "{}"));

        var result = BetaReportClient.Send(app, CreateReport(app), handler);

        Assert.False(result.Succeeded);
        Assert.Equal("consent_required", result.ErrorCode);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void PostsOnlyAConsentGatedRedactedPayloadWithoutIdentifyingHeaders()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        const string endpoint = "https://example.invalid/receiver";
        var id = Guid.NewGuid().ToString("D");
        ConfigureConsent(fixture, endpoint, id);
        var baseReport = CreateReport(app);
        var report = baseReport with
        {
            HardwareAndSystem = baseReport.HardwareAndSystem with
            {
                Cpu = $"CPU {Environment.UserName} {Environment.MachineName}",
                StorageDevices = [@"C:\Users\private-user\secret.txt"]
            },
            ErrorsAndWarnings = new RunReportErrorsAndWarnings(
                [new RunReportError("stage", "MachineName: DEV-HOST; serial: ABCD1234; qa@example.test; 198.51.100.9; 00:11:22:33:44:55")],
                [], [])
        };
        const string documentUrl = "https://docs.google.com/document/d/fake-document-id/edit";
        using var handler = new RecordingHandler(Json(HttpStatusCode.Created,
            $$"""{"ok":true,"documentUrl":"{{documentUrl}}","runId":"run-1"}"""));

        var result = BetaReportClient.Send(app, report, handler);

        Assert.True(result.Succeeded);
        Assert.Equal(documentUrl, result.DocumentUrl);
        Assert.Equal("run-1", result.RunId);
        Assert.Equal(TimeSpan.FromSeconds(15), BetaReportClient.RequestTimeout);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(endpoint, request.Uri!.AbsoluteUri);
        Assert.Equal("application/json", request.ContentType);
        Assert.False(request.Headers.ContainsKey("User-Agent"));
        Assert.False(request.Headers.ContainsKey("Authorization"));
        Assert.False(request.Headers.ContainsKey("Cookie"));
        Assert.False(request.Headers.ContainsKey("Referer"));
        Assert.DoesNotContain(request.Headers.Keys, key => key.StartsWith("X-", StringComparison.OrdinalIgnoreCase));

        using var payload = JsonDocument.Parse(request.Body!);
        var root = payload.RootElement;
        Assert.Equal("report", root.GetProperty("action").GetString());
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(id, root.GetProperty("installationId").GetString());
        Assert.Equal("PC beta", root.GetProperty("pcName").GetString());
        Assert.Equal(Code, root.GetProperty("code").GetString());
        var sentReport = root.GetProperty("report");
        Assert.Equal("PC beta", sentReport.GetProperty("identification").GetProperty("pcName").GetString());
        Assert.Equal(id, sentReport.GetProperty("identification").GetProperty("installationId").GetString());
        Assert.True(sentReport.GetProperty("consent").GetProperty("userConsentGiven").GetBoolean());
        Assert.Equal(12, sentReport.EnumerateObject().Count() - 1);
        foreach (var privateText in new[]
                 {
                     Environment.UserName, Environment.MachineName, "DEV-HOST", "ABCD1234", "qa@example.test",
                     "198.51.100.9", "00:11:22:33:44:55", @"C:\Users\private-user\secret.txt"
                 }.Where(value => !string.IsNullOrEmpty(value)))
            Assert.DoesNotContain(privateText, request.Body!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FollowsOnlyTheAppsScriptContentServiceRedirectWithoutResendingTheBody()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        const string endpoint = "https://script.google.com/macros/s/fake-deployment/exec";
        ConfigureConsent(fixture, endpoint, Guid.NewGuid().ToString("D"));
        using var handler = new RecordingHandler(
            new HttpResponseMessage(HttpStatusCode.Found)
            {
                Headers = { Location = new Uri("https://script.googleusercontent.com/macros/echo?key=fake") }
            },
            Json(HttpStatusCode.OK, "{\"ok\":true,\"documentUrl\":null,\"runId\":\"run-2\"}"));

        var result = BetaReportClient.Send(app, CreateReport(app), handler);

        Assert.True(result.Succeeded);
        Assert.Equal("run-2", result.RunId);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Equal(HttpMethod.Get, handler.Requests[1].Method);
        Assert.Null(handler.Requests[1].Body);
        Assert.Equal("script.googleusercontent.com", handler.Requests[1].Uri!.Host);
    }

    [Fact]
    public void DoesNotFollowAnAppsScriptRedirectToAnotherHost()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        const string endpoint = "https://script.google.com/macros/s/fake-deployment/exec";
        ConfigureConsent(fixture, endpoint, Guid.NewGuid().ToString("D"));
        using var handler = new RecordingHandler(new HttpResponseMessage(HttpStatusCode.Found)
        {
            Headers = { Location = new Uri("https://attacker.example/collect") }
        });

        var result = BetaReportClient.Send(app, CreateReport(app), handler);

        Assert.False(result.Succeeded);
        Assert.Equal("receiver_rejected", result.ErrorCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public void RevokedConsentAfterReviewStopsThePreparedRequest()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        const string endpoint = "https://example.invalid/receiver";
        ConfigureConsent(fixture, endpoint, Guid.NewGuid().ToString("D"));
        var prepared = Assert.IsType<PreparedBetaReport>(BetaReportClient.PrepareRequest(app.Settings, CreateReport(app)));
        var settings = app.Settings;
        (settings with { Beta = settings.BetaOrDefault with { Enabled = false, ConsentEndpoint = null } }).Save(fixture.Directory);
        using var handler = new RecordingHandler(Json(HttpStatusCode.Created, "{\"ok\":true}"));

        var result = BetaReportClient.SendPrepared(app, prepared, handler);

        Assert.False(result.Succeeded);
        Assert.Equal("consent_required", result.ErrorCode);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void ReturnsReceiverErrorCodesFromJsonEvenWhenAppsScriptUsesHttp200()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver", Guid.NewGuid().ToString("D"));
        using var handler = new RecordingHandler(Json(HttpStatusCode.OK,
            "{\"ok\":false,\"error\":\"daily_limit_reached\"}"));

        var result = BetaReportClient.Send(app, CreateReport(app), handler);

        Assert.False(result.Succeeded);
        Assert.Equal("daily_limit_reached", result.ErrorCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public void ReturnsWhitelistedWorkerErrorCodesFromNonSuccessResponses()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/v1/beta-report", Guid.NewGuid().ToString("D"));
        using var handler = new RecordingHandler(Json(HttpStatusCode.TooManyRequests,
            "{\"ok\":false,\"error\":\"daily_limit_reached\"}"));

        var result = BetaReportClient.Send(app, CreateReport(app), handler);

        Assert.False(result.Succeeded);
        Assert.Equal("daily_limit_reached", result.ErrorCode);
    }

    [Fact]
    public void RejectsDocumentLinksOutsideGoogleDocs()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        ConfigureConsent(fixture, "https://example.invalid/receiver", Guid.NewGuid().ToString("D"));
        using var handler = new RecordingHandler(Json(HttpStatusCode.Created,
            "{\"ok\":true,\"documentUrl\":\"https://attacker.example/fake\",\"runId\":\"run-3\"}"));

        var result = BetaReportClient.Send(app, CreateReport(app), handler);

        Assert.False(result.Succeeded);
        Assert.Equal("invalid_response", result.ErrorCode);
        Assert.Single(handler.Requests);
    }

    private static RunReport CreateReport(AppServices app) => RunReportFactory.Create(app,
        DateTimeOffset.Parse("2026-12-07T12:00:00Z", CultureInfo.InvariantCulture), TimeSpan.FromSeconds(1), RunReportMode.Simulation);

    private static void ConfigureConsent(MenuFixture fixture, string endpoint, string id) =>
        new AppSettings(Beta: new BetaSettings("PC beta", id, Enabled: true, Prompted: true, endpoint, Code,
            ConsentEndpoint: endpoint)).Save(fixture.Directory);

    private static HttpResponseMessage Json(HttpStatusCode status, string body) => new(status)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private sealed class RecordingHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new(responses);
        public List<CapturedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            var headers = request.Headers.ToDictionary(pair => pair.Key, pair => string.Join(",", pair.Value), StringComparer.OrdinalIgnoreCase);
            Requests.Add(new CapturedRequest(request.Method, request.RequestUri, body,
                request.Content?.Headers.ContentType?.MediaType, headers));
            return _responses.Dequeue();
        }
    }

    private sealed record CapturedRequest(HttpMethod Method, Uri? Uri, string? Body, string? ContentType,
        IReadOnlyDictionary<string, string> Headers);
}
