using System.Net;
using System.Net.Http;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class BetaDeletionClientTests
{
    [Fact]
    public void ExplicitDeletionRequestSendsOnlyTheProtectedBearerToTheServer()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = Guid.NewGuid().ToString("D");
        const string endpoint = "https://example.invalid/receiver";
        const string code = "fake-beta-code";
        new AppSettings(Beta: new BetaSettings("PC beta", id, Endpoint: endpoint, Code: code)).Save(fixture.Directory);
        var tokenStore = TokenStore(fixture, endpoint, id);
        using var handler = new RecordingHandler();
        string? question = null;

        var sent = false;
        ConsoleReviewTests.Draw(_ => sent = BetaDeletionClient.RequestDeletion(app, text =>
        {
            question = text;
            return true;
        }, handler, tokenStore), app, "");

        Assert.True(sent);
        Assert.Contains(id, question, StringComparison.Ordinal);
        Assert.Contains(endpoint, question, StringComparison.Ordinal);
        Assert.Equal(1, handler.Calls);
        Assert.Equal(HttpMethod.Delete, handler.Method);
        Assert.Equal(endpoint + "/v1/installations/me", handler.RequestUri!.AbsoluteUri);
        Assert.Empty(handler.RequestUri.Query);
        Assert.Equal("Bearer fixture-token", handler.Authorization);
        Assert.Null(handler.Body);
        Assert.False(File.Exists(TokenPath(fixture)));
    }

    [Fact]
    public void RefusalOrMissingInstallationIdMakesNoNetworkCall()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        new AppSettings(Beta: new BetaSettings(Endpoint: "https://example.invalid/receiver", Code: "fake-beta-code")).Save(fixture.Directory);
        using var handler = new RecordingHandler();

        var refused = false;
        ConsoleReviewTests.Draw(_ => refused = BetaDeletionClient.RequestDeletion(app, _ => false, handler), app, "");

        Assert.False(refused);
        Assert.Equal(0, handler.Calls);
        var missingId = true;
        ConsoleReviewTests.Draw(_ => missingId = BetaDeletionClient.RequestDeletion(app, _ => true, handler), app, "");
        Assert.False(missingId);
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public void HttpFailureDoesNotReportDeletionAsComplete()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        using var handler = new RecordingHandler(status: HttpStatusCode.BadRequest);
        var endpoint = "https://example.invalid/receiver";
        var id = Guid.NewGuid().ToString("D");
        new AppSettings(Beta: new BetaSettings("PC beta", id, Endpoint: endpoint, Code: "fake-beta-code")).Save(fixture.Directory);
        var tokenStore = TokenStore(fixture, endpoint, id);

        var deleted = false;
        ConsoleReviewTests.Draw(_ => deleted = BetaDeletionClient.RequestDeletion(app, _ => true, handler, tokenStore), app, "");

        Assert.False(deleted);
        Assert.Equal(1, handler.Calls);
    }

    private sealed class RecordingHandler(string body = "", HttpStatusCode status = HttpStatusCode.NoContent) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public HttpMethod? Method { get; private set; }
        public Uri? RequestUri { get; private set; }
        public string? Authorization { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Method = request.Method;
            RequestUri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString();
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status)
            {
                Content = string.IsNullOrEmpty(body) ? null : new StringContent(body, System.Text.Encoding.UTF8, "application/json")
            };
        }
    }

    private static BetaInstallationTokenStore TokenStore(MenuFixture fixture, string server, string id)
    {
        var store = new BetaInstallationTokenStore(TokenPath(fixture), new TestProtector());
        store.Save(new BetaInstallationToken(server, id, "fixture-token"));
        return store;
    }

    private static string TokenPath(MenuFixture fixture) => Path.Combine(fixture.Directory, "beta-token.dat");

    private sealed class TestProtector : NovaisBoost.App.Telemetry.IUserDataProtector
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
