using NovaisBoost.Server.Api.Webhooks;

namespace NovaisBoost.Server.Tests;

public sealed class WebhookEndpointParserTests
{
    [Theory]
    [InlineData("https://discord.com/api/webhooks/12345678/abcdefgh-token", WebhookProvider.Discord, null)]
    [InlineData("https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=123456789", WebhookProvider.Telegram, "123456789")]
    [InlineData("https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=-100123456789", WebhookProvider.Telegram, "-100123456789")]
    [InlineData("https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=@novais_alertas", WebhookProvider.Telegram, "@novais_alertas")]
    public void AcceptsOnlySupportedWebhookDestinations(string value, WebhookProvider expectedProvider, string? expectedChatId)
    {
        Assert.True(WebhookEndpointParser.TryParse(value, out var uri, out var provider, out var chatId));
        Assert.NotNull(uri);
        Assert.Equal(expectedProvider, provider);
        Assert.Equal(expectedChatId, chatId);
    }

    [Theory]
    [InlineData("http://discord.com/api/webhooks/12345678/abcdefgh-token")]
    [InlineData("https://discord.com:8443/api/webhooks/12345678/abcdefgh-token")]
    [InlineData("https://discord.com/api/webhooks/12345678/abcdefgh-token?")]
    [InlineData("https://user@discord.com/api/webhooks/12345678/abcdefgh-token")]
    [InlineData("https://discord.com/api/webhooks/12345678/abcdefgh-token/extra")]
    [InlineData("https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage")]
    [InlineData("https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=123&text=extra")]
    [InlineData("https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=%31%32%33")]
    [InlineData("https://api.telegram.org/bot123456:ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghi/sendMessage?chat_id=abc")]
    public void RejectsUnsafeOrIncompleteWebhookDestinations(string value)
    {
        Assert.False(WebhookEndpointParser.TryParse(value, out _, out _, out _), $"Unexpectedly accepted {value}");
    }
}
