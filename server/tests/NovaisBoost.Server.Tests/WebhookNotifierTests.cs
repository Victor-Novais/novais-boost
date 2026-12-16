using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NovaisBoost.Server.Api.Webhooks;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Tests;

public sealed class WebhookNotifierTests
{
    private static readonly byte[] EncryptionKey = Enumerable.Range(0, 32).Select(value => (byte)value).ToArray();
    private static string EncryptionKeyBase64 => Convert.ToBase64String(EncryptionKey);

    [Fact]
    public async Task DiscordDeliveryDisablesMentionsAndSendsOnlyAlertMetadata()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        using var client = new HttpClient(handler);
        var notifier = CreateNotifier(client);
        var protectedUrl = Protect("https://discord.com/api/webhooks/12345678/secret-token-12345678");

        var delivered = await notifier.NotifyAsync(Alert("everyone @everyone"), protectedUrl, CancellationToken.None);

        Assert.True(delivered);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("discord.com", handler.RequestUri!.Host);
        Assert.DoesNotContain("secret-token", handler.Body, StringComparison.Ordinal);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Empty(body.RootElement.GetProperty("allowed_mentions").GetProperty("parse").EnumerateArray());
        var content = body.RootElement.GetProperty("content").GetString();
        Assert.NotNull(content);
        Assert.Contains("Key:", content!, StringComparison.Ordinal);
        Assert.Contains("everyone", content!, StringComparison.Ordinal);
        Assert.DoesNotContain('@', content!);
    }

    [Fact]
    public async Task TelegramDeliveryUsesTheEncryptedChatIdAndExactBotEndpoint()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var client = new HttpClient(handler);
        var notifier = CreateNotifier(client);
        var protectedUrl = Protect("https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=-100123456789");

        var delivered = await notifier.NotifyAsync(Alert("tweak-one"), protectedUrl, CancellationToken.None);

        Assert.True(delivered);
        Assert.Equal("api.telegram.org", handler.RequestUri!.Host);
        Assert.Equal("-100123456789", handler.RequestUri.Query[9..]);
        using var body = JsonDocument.Parse(handler.Body!);
        Assert.Equal("-100123456789", body.RootElement.GetProperty("chat_id").GetString());
        Assert.DoesNotContain("Bot123456", handler.Body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RedirectAndTransportFailureAreReportedWithoutFollowingOrThrowing()
    {
        var redirectHandler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Redirect)
        {
            Headers = { Location = new Uri("https://attacker.example.invalid/collect") }
        });
        using var redirectClient = new HttpClient(redirectHandler);
        var notifier = CreateNotifier(redirectClient);
        var protectedUrl = Protect("https://discord.com/api/webhooks/12345678/secret-token-12345678");

        Assert.False(await notifier.NotifyAsync(Alert("key"), protectedUrl, CancellationToken.None));
        Assert.Equal(1, redirectHandler.RequestCount);

        using var failingClient = new HttpClient(new RecordingHandler(_ => throw new HttpRequestException("failed")));
        var failingNotifier = CreateNotifier(failingClient);
        Assert.False(await failingNotifier.NotifyAsync(Alert("key"), protectedUrl, CancellationToken.None));
    }

    [Fact]
    public async Task InvalidCiphertextNeverMakesAnHttpRequest()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        using var client = new HttpClient(handler);
        var notifier = CreateNotifier(client);

        Assert.False(await notifier.NotifyAsync(Alert("key"), "not-a-ciphertext", CancellationToken.None));
        Assert.Equal(0, handler.RequestCount);
    }

    private static WebhookNotifier CreateNotifier(HttpClient client)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Webhook:EncryptionKey"] = EncryptionKeyBase64 })
            .Build();
        return new WebhookNotifier(client, configuration, NullLogger<WebhookNotifier>.Instance);
    }

    private static string Protect(string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        try
        {
            return TotpSecretProtector.Protect(bytes, EncryptionKeyBase64);
        }
        finally
        {
            System.Security.Cryptography.CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private static AlertRecord Alert(string key) => new()
    {
        Id = Guid.NewGuid(),
        Kind = "tweak_failure_multi_pc",
        Key = key,
        Severity = "high",
        OpenedAt = DateTimeOffset.UtcNow,
        LastSeenAt = DateTimeOffset.UtcNow,
        Details = "{}"
    };

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public HttpMethod? Method { get; private set; }
        public string? Body { get; private set; }
        public int RequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            RequestUri = request.RequestUri;
            Method = request.Method;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return responseFactory(request);
        }
    }
}
