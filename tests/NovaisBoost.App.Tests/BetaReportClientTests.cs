using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class BetaReportClientTests
{
    private const string Code = "fake-beta-code-55";
    private const string Server = "https://api.example.invalid";
    private const string Token = "fake-installation-token";

    [Fact]
    public void NoConsentMeansTheReportNeverReachesTheTransport()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        new AppSettings(Beta: new BetaSettings(Endpoint: Server, Code: Code)).Save(fixture.Directory);
        using var handler = new RecordingHandler(Json(HttpStatusCode.Created, "{\"token\":\"unused\"}"));

        var result = BetaReportClient.Send(app, CreateReport(app), handler, TokenStore(fixture));

        Assert.False(result.Succeeded);
        Assert.Equal("consent_required", result.ErrorCode);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void RegistersOnlyAfterConsentAndPostsOnlyRedactedReportWithBearerToken()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = Guid.NewGuid().ToString("D");
        ConfigureConsent(fixture, id);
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
        using var handler = new RecordingHandler(
            Json(HttpStatusCode.Created, $$"""{"token":"{{Token}}"}"""),
            Json(HttpStatusCode.Accepted, "{\"runId\":\"run-1\",\"duplicate\":false}"));
        var tokenStore = TokenStore(fixture);

        var result = BetaReportClient.Send(app, report, handler, tokenStore);

        Assert.True(result.Succeeded);
        Assert.Equal("run-1", result.RunId);
        Assert.Null(result.DocumentUrl);
        Assert.Equal(TimeSpan.FromSeconds(15), BetaReportClient.RequestTimeout);
        Assert.Equal(2, handler.Requests.Count);
        var registration = handler.Requests[0];
        Assert.Equal(HttpMethod.Post, registration.Method);
        Assert.Equal("/v1/installations", registration.Uri!.AbsolutePath);
        Assert.Equal(Server, registration.Uri.GetLeftPart(UriPartial.Authority));
        Assert.Equal("application/json", registration.ContentType);
        Assert.False(registration.Headers.ContainsKey("Authorization"));
        using (var registrationJson = JsonDocument.Parse(registration.Body!))
        {
            Assert.Equal(Code, registrationJson.RootElement.GetProperty("betaCode").GetString());
            Assert.Equal(id, registrationJson.RootElement.GetProperty("installationId").GetString());
            Assert.Equal("PC beta", registrationJson.RootElement.GetProperty("pcName").GetString());
            Assert.Equal(Program.Version, registrationJson.RootElement.GetProperty("appVersion").GetString());
        }

        var request = handler.Requests[1];
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("/v1/reports", request.Uri!.AbsolutePath);
        Assert.Equal("application/json", request.ContentType);
        Assert.Equal($"Bearer {Token}", request.Headers["Authorization"]);
        Assert.False(request.Headers.ContainsKey("Cookie"));
        Assert.False(request.Headers.ContainsKey("Referer"));
        Assert.DoesNotContain(request.Headers.Keys, key => key.StartsWith("X-", StringComparison.OrdinalIgnoreCase));

        using var payload = JsonDocument.Parse(request.Body!);
        var root = payload.RootElement;
        Assert.False(root.TryGetProperty("action", out _));
        Assert.Equal("PC beta", root.GetProperty("identification").GetProperty("pcName").GetString());
        Assert.Equal(id, root.GetProperty("identification").GetProperty("installationId").GetString());
        Assert.True(root.GetProperty("consent").GetProperty("userConsentGiven").GetBoolean());
        Assert.Equal(13, root.EnumerateObject().Count());
        foreach (var privateText in new[]
                 {
                     Environment.UserName, Environment.MachineName, "DEV-HOST", "ABCD1234", "qa@example.test",
                     "198.51.100.9", "00:11:22:33:44:55", @"C:\Users\private-user\secret.txt"
                 }.Where(value => !string.IsNullOrEmpty(value)))
            Assert.DoesNotContain(privateText, request.Body!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(Token, tokenStore.Read(Server, id)?.Value);
        Assert.DoesNotContain(Token, File.ReadAllText(TokenPath(fixture)), StringComparison.Ordinal);
    }

    [Fact]
    public void ReusesTheProtectedInstallationTokenForLaterReports()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = Guid.NewGuid().ToString("D");
        ConfigureConsent(fixture, id);
        var store = TokenStore(fixture);
        store.Save(new BetaInstallationToken(Server, id, Token));
        using var handler = new RecordingHandler(Json(HttpStatusCode.Accepted, "{\"runId\":\"run-2\",\"duplicate\":true}"));

        var result = BetaReportClient.Send(app, CreateReport(app), handler, store);

        Assert.True(result.Succeeded);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("/v1/reports", request.Uri!.AbsolutePath);
        Assert.Equal($"Bearer {Token}", request.Headers["Authorization"]);
    }

    [Fact]
    public void RevokedConsentAfterReviewStopsRegistrationAndReportRequests()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = Guid.NewGuid().ToString("D");
        ConfigureConsent(fixture, id);
        var prepared = Assert.IsType<PreparedBetaReport>(BetaReportClient.PrepareRequest(app.Settings, CreateReport(app)));
        var settings = app.Settings;
        (settings with { Beta = settings.BetaOrDefault with { Enabled = false, ConsentEndpoint = null } }).Save(fixture.Directory);
        using var handler = new RecordingHandler(Json(HttpStatusCode.Created, $$"""{"token":"{{Token}}"}"""));

        var result = BetaReportClient.SendPrepared(app, prepared, handler, TokenStore(fixture));

        Assert.False(result.Succeeded);
        Assert.Equal("consent_required", result.ErrorCode);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData((HttpStatusCode)530)]
    public void MapsTunnelAndGatewayFailuresToServerOffline(HttpStatusCode status)
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = Guid.NewGuid().ToString("D");
        ConfigureConsent(fixture, id);
        var store = TokenStore(fixture);
        store.Save(new BetaInstallationToken(Server, id, Token));
        using var handler = new RecordingHandler(new HttpResponseMessage(status));

        var result = BetaReportClient.Send(app, CreateReport(app), handler, store);

        Assert.False(result.Succeeded);
        Assert.Equal("server_offline", result.ErrorCode);
        Assert.Single(handler.Requests);
    }

    private static RunReport CreateReport(AppServices app) => RunReportFactory.Create(app,
        DateTimeOffset.Parse("2026-12-07T12:00:00Z", CultureInfo.InvariantCulture), TimeSpan.FromSeconds(1), RunReportMode.Simulation);

    private static void ConfigureConsent(MenuFixture fixture, string id) =>
        new AppSettings(Beta: new BetaSettings("PC beta", id, Enabled: true, Prompted: true, Server, Code,
            ConsentEndpoint: Server)).Save(fixture.Directory);

    private static string TokenPath(MenuFixture fixture) => Path.Combine(fixture.Directory, "beta-token.dat");
    private static BetaInstallationTokenStore TokenStore(MenuFixture fixture) =>
        new(TokenPath(fixture), new TestProtector());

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

    private sealed class TestProtector : IUserDataProtector
    {
        public byte[] Protect(ReadOnlySpan<byte> data) => Transform(data);
        public byte[] Unprotect(ReadOnlySpan<byte> data) => Transform(data);
        private static byte[] Transform(ReadOnlySpan<byte> data)
        {
            var result = data.ToArray();
            for (var index = 0; index < result.Length; index++)
                result[index] ^= 0xA5;
            return result;
        }
    }
}
