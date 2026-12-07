using System.Net;
using System.Net.Http;
using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class BetaDeletionClientTests
{
    [Fact]
    public void ExplicitDeletionRequestSendsOnlyTheInstallationIdAndCodeToTheFakeReceiver()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var id = Guid.NewGuid().ToString("D");
        const string endpoint = "https://example.invalid/receiver";
        const string code = "fake-beta-code";
        new AppSettings(Beta: new BetaSettings(InstallationId: id, Endpoint: endpoint, Code: code)).Save(fixture.Directory);
        using var handler = new RecordingHandler();
        string? question = null;

        var sent = false;
        ConsoleReviewTests.Draw(_ => sent = BetaDeletionClient.RequestDeletion(app, text =>
        {
            question = text;
            return true;
        }, handler), app, "");

        Assert.True(sent);
        Assert.Contains(id, question, StringComparison.Ordinal);
        Assert.Contains(endpoint, question, StringComparison.Ordinal);
        Assert.Equal(1, handler.Calls);
        Assert.Equal(endpoint, handler.RequestUri!.AbsoluteUri);
        Assert.Empty(handler.RequestUri.Query);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal("delete", body.RootElement.GetProperty("action").GetString());
        Assert.Equal(id, body.RootElement.GetProperty("installationId").GetString());
        Assert.Equal(code, body.RootElement.GetProperty("code").GetString());
        Assert.Equal(3, body.RootElement.EnumerateObject().Count());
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
    public void HttpSuccessWithReceiverErrorDoesNotReportDeletionAsComplete()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        new AppSettings(Beta: new BetaSettings(InstallationId: Guid.NewGuid().ToString("D"),
            Endpoint: "https://example.invalid/receiver", Code: "fake-beta-code")).Save(fixture.Directory);
        using var handler = new RecordingHandler("{\"ok\":false,\"error\":\"receiver_error\"}");

        var deleted = false;
        ConsoleReviewTests.Draw(_ => deleted = BetaDeletionClient.RequestDeletion(app, _ => true, handler), app, "");

        Assert.False(deleted);
        Assert.Equal(1, handler.Calls);
    }

    private sealed class RecordingHandler(string body = "{\"ok\":true,\"deleted\":true}") : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public Uri? RequestUri { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            RequestUri = request.RequestUri;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
            };
        }
    }
}
