using System.Net;
using System.Net.Http;
using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class CommunityClientTests
{
    private static readonly LocalEvidenceEntry Result = new(
        "game-mode", "Windows", "Fixture", Verdict.RealGain, 2, 3, 1, 5, DateTimeOffset.UnixEpoch);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommunityOnlySendsAndQueriesWithConsent(bool enabled)
    {
        using var fixture = new MenuFixture();
        var installationId = Configure(fixture, enabled);
        var app = fixture.Create([]);
        using var transport = new Transport("""
            [{"tweak":"game-mode","samples":30,"onePercentLowChange":3,"ciLowPercent":1,"ciHighPercent":5},
             {"tweak":"game-mode","samples":35,"onePercentLowChange":2,"ciLowPercent":1,"ciHighPercent":3}]
            """);

        CommunityClient.Send(app, [Result], transport, TokenStore(fixture, installationId));
        var evidence = CommunityClient.Query(app, transport);

        if (!enabled)
        {
            Assert.Empty(transport.Requests);
            Assert.Empty(evidence);
            return;
        }
        Assert.Equal(30, evidence["game-mode"].Samples);
        Assert.Collection(transport.Requests,
            sent =>
            {
                Assert.Equal(HttpMethod.Post, sent.Method);
                Assert.Equal("beta.invalid", sent.Uri.Host);
                Assert.Equal("/v1/community/results", sent.Uri.AbsolutePath);
                using var payload = JsonDocument.Parse(sent.Body!);
                Assert.Equal("game-mode", payload.RootElement[0].GetProperty("tweaks")[0].GetString());
            },
            query =>
            {
                Assert.Equal(HttpMethod.Get, query.Method);
                Assert.Equal("beta.invalid", query.Uri.Host);
                Assert.Equal("/v1/community/evidence", query.Uri.AbsolutePath);
                Assert.StartsWith("?cpu=", query.Uri.Query, StringComparison.Ordinal);
                Assert.Contains("&gpu=", query.Uri.Query, StringComparison.Ordinal);
                Assert.Null(query.Body);
            });
        Assert.Empty(fixture.Events);
    }

    [Theory]
    [InlineData("{")]
    [InlineData(null)]
    public void UnavailableCommunityReturnsNoEvidenceAndNeverBlocksAProof(string? response)
    {
        using var fixture = new MenuFixture();
        var installationId = Configure(fixture, true);
        var app = fixture.Create([]);
        using var transport = new Transport(response);

        CommunityClient.Send(app, [Result], transport, TokenStore(fixture, installationId));
        Assert.Empty(CommunityClient.Query(app, transport));
        Assert.Collection(transport.Requests,
            post => Assert.Equal("/v1/community/results", post.Uri.AbsolutePath),
            query => Assert.Equal("/v1/community/evidence", query.Uri.AbsolutePath));
        Assert.Empty(fixture.Events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ClassSummaryIsReadOnlyAfterCommunityConsent(bool enabled)
    {
        using var fixture = new MenuFixture();
        Configure(fixture, enabled);
        var app = fixture.Create([]);
        using var transport = new Transport(null, """[{"class":"Outro CPU + Outro GPU","results":35,"tweaks":[{"tweak":"game-mode","samples":32,"onePercentLowChange":4.2,"ciLowPercent":1.1,"ciHighPercent":7.3}]}]""");

        var summary = CommunityClient.QueryClassEvidence(app, transport);

        if (!enabled)
        {
            Assert.Empty(summary);
            Assert.Empty(transport.Requests);
            return;
        }
        var item = Assert.Single(summary);
        Assert.Equal("Outro CPU + Outro GPU", item.HardwareClass);
        Assert.Equal(32, Assert.Single(item.Tweaks).Samples);
        Assert.Collection(transport.Requests, request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/v1/community/summary", request.Uri.AbsolutePath);
            Assert.Null(request.Body);
        });
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void ConsentForAnotherServerNeverSendsOrQueriesTheCommunityApi()
    {
        using var fixture = new MenuFixture();
        new AppSettings(Community: new(true, Prompted: true, Endpoint: "https://old-server.invalid"),
            Beta: new BetaSettings("PC beta", Guid.NewGuid().ToString("D"), Endpoint: "https://beta.invalid",
                Code: "fake-beta-code")).Save(fixture.Directory);
        var app = fixture.Create([]);
        using var transport = new Transport("[]");

        CommunityClient.Send(app, [Result], transport);
        Assert.Empty(CommunityClient.Query(app, transport));
        Assert.Empty(CommunityClient.QueryClassEvidence(app, transport));

        Assert.Empty(transport.Requests);
    }

    private sealed class Transport(string? response, string? summaryResponse = null) : HttpMessageHandler
    {
        public List<(HttpMethod Method, Uri Uri, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method, request.RequestUri!, body));
            var selectedResponse = request.RequestUri?.AbsolutePath == "/v1/community/summary" ? summaryResponse ?? response : response;
            if (selectedResponse is null)
                throw new HttpRequestException("fixture offline");
            return new HttpResponseMessage(request.RequestUri?.AbsolutePath == "/v1/community/results"
                ? HttpStatusCode.Accepted : HttpStatusCode.OK) { Content = new StringContent(selectedResponse) };
        }
    }

    private static string Configure(MenuFixture fixture, bool enabled)
    {
        var id = Guid.NewGuid().ToString("D");
        const string server = "https://beta.invalid";
        new AppSettings(Community: new(enabled, Endpoint: server), Beta: new BetaSettings("PC beta", id,
            Endpoint: server, Code: "fake-beta-code")).Save(fixture.Directory);
        return id;
    }

    private static BetaInstallationTokenStore TokenStore(MenuFixture fixture, string id)
    {
        var store = new BetaInstallationTokenStore(Path.Combine(fixture.Directory, "beta-token.dat"), new TestProtector());
        store.Save(new BetaInstallationToken("https://beta.invalid", id, "fake-installation-token"));
        return store;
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
