using System.Net;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class BetaStatusCommandTests
{
    [Fact]
    public void StatusDoesNotUseTheNetworkUnlessTestingWasRequested()
    {
        using var fixture = new MenuFixture();
        new AppSettings(Beta: new BetaSettings("PC beta", Guid.NewGuid().ToString("D"), Enabled: true,
            Prompted: true, Endpoint: "https://example.invalid", Code: "fake-beta-code",
            ConsentEndpoint: "https://example.invalid")).Save(fixture.Directory);
        var app = fixture.Create([]);
        using var handler = new HealthHandler(HttpStatusCode.OK);

        ConsoleReviewTests.Draw(_ => BetaStatusCommand.Run(app, transport: handler), app, "");

        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public void TestOptionChecksOnlyTheHealthEndpointAndReportsTheResult()
    {
        using var fixture = new MenuFixture();
        new AppSettings(Beta: new BetaSettings("PC beta", Guid.NewGuid().ToString("D"), Enabled: true,
            Prompted: true, Endpoint: "https://example.invalid", Code: "fake-beta-code",
            ConsentEndpoint: "https://example.invalid")).Save(fixture.Directory);
        var app = fixture.Create([]);
        using var handler = new HealthHandler(HttpStatusCode.OK);

        var output = ConsoleReviewTests.Draw(_ => BetaStatusCommand.Run(app, testServer: true, transport: handler), app, "");

        Assert.Equal(1, handler.Calls);
        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal("/health", handler.Path);
        Assert.Contains(Strings.T("beta.status.server.online"), output, StringComparison.Ordinal);
    }

    [Fact]
    public void UnavailableHealthEndpointIsReportedWithoutAnErrorTone()
    {
        using var fixture = new MenuFixture();
        new AppSettings(Beta: new BetaSettings("PC beta", Guid.NewGuid().ToString("D"), Enabled: true,
            Prompted: true, Endpoint: "https://example.invalid", Code: "fake-beta-code",
            ConsentEndpoint: "https://example.invalid")).Save(fixture.Directory);
        var app = fixture.Create([]);
        using var handler = new HealthHandler(HttpStatusCode.ServiceUnavailable);

        var output = ConsoleReviewTests.Draw(_ => BetaStatusCommand.Run(app, testServer: true, transport: handler), app, "");

        Assert.Contains(Strings.T("beta.status.server.offline"), output, StringComparison.Ordinal);
        Assert.DoesNotContain("Error", output, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class HealthHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public HttpMethod? Method { get; private set; }
        public string? Path { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Method = request.Method;
            Path = request.RequestUri?.AbsolutePath;
            return Task.FromResult(new HttpResponseMessage(status));
        }
    }
}
