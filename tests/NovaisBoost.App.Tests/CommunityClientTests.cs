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
        new AppSettings(Community: new(enabled, Endpoint: "https://community.invalid/")).Save(fixture.Directory);
        var app = fixture.Create([]);
        using var transport = new Transport("""
            [{"tweak":"game-mode","samples":30,"onePercentLowChange":3,"ciLowPercent":1,"ciHighPercent":5},
             {"tweak":"game-mode","samples":35,"onePercentLowChange":2,"ciLowPercent":1,"ciHighPercent":3}]
            """);

        CommunityClient.Send(app, [Result], transport);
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
                Assert.Equal("/v1/results", sent.Uri.AbsolutePath);
                using var payload = JsonDocument.Parse(sent.Body!);
                Assert.Equal("game-mode", payload.RootElement.GetProperty("tweaks")[0].GetString());
            },
            query =>
            {
                Assert.Equal(HttpMethod.Get, query.Method);
                Assert.Equal("/v1/evidence", query.Uri.AbsolutePath);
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
        new AppSettings(Community: new(true, Endpoint: "https://community.invalid")).Save(fixture.Directory);
        var app = fixture.Create([]);
        using var transport = new Transport(response);

        CommunityClient.Send(app, [Result], transport);
        Assert.Empty(CommunityClient.Query(app, transport));
        Assert.Equal(2, transport.Requests.Count);
        Assert.Empty(fixture.Events);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ClassSummaryIsReadOnlyAfterCommunityConsent(bool enabled)
    {
        using var fixture = new MenuFixture();
        new AppSettings(Community: new(enabled, Endpoint: "https://community.invalid")).Save(fixture.Directory);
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
            Assert.Equal("/v1/summary", request.Uri.AbsolutePath);
            Assert.Null(request.Body);
        });
        Assert.Empty(fixture.Events);
    }

    private sealed class Transport(string? response, string? summaryResponse = null) : HttpMessageHandler
    {
        public List<(HttpMethod Method, Uri Uri, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method, request.RequestUri!, body));
            var selectedResponse = request.RequestUri?.AbsolutePath == "/v1/summary" ? summaryResponse ?? response : response;
            if (selectedResponse is null)
                throw new HttpRequestException("fixture offline");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(selectedResponse) };
        }
    }
}
