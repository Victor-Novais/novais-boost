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

    private sealed class Transport(string? response) : HttpMessageHandler
    {
        public List<(HttpMethod Method, Uri Uri, string? Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.Method, request.RequestUri!, body));
            if (response is null)
                throw new HttpRequestException("fixture offline");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(response) };
        }
    }
}
