using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Webhooks;

public sealed partial class WebhookNotifier(
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<WebhookNotifier> logger) : IWebhookNotifier
{
    public async Task<bool> NotifyAsync(AlertRecord alert, string protectedUrl, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(alert);
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedUrl);
        cancellationToken.ThrowIfCancellationRequested();

        var encryptionKey = configuration["Webhook:EncryptionKey"];
        string destination;
        byte[] plaintext;
        try
        {
            plaintext = TotpSecretProtector.Unprotect(protectedUrl, encryptionKey);
        }
        catch (Exception exception) when (exception is CryptographicException or FormatException or InvalidOperationException)
        {
            LogWebhookDecryptionFailed(logger);
            return false;
        }

        try
        {
            destination = Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }

        if (!WebhookEndpointParser.TryParse(destination, out var uri, out var provider, out var chatId))
        {
            LogWebhookDestinationInvalid(logger);
            return false;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, uri);
        request.Content = provider switch
        {
            WebhookProvider.Discord => JsonContent.Create(new DiscordMessage(
                CreateMessage(alert),
                new DiscordAllowedMentions([]))),
            WebhookProvider.Telegram => JsonContent.Create(new TelegramMessage(chatId!, CreateMessage(alert))),
            _ => throw new InvalidOperationException("Unsupported alert webhook provider.")
        };

        try
        {
            using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return true;
            }

            LogWebhookStatus(logger, (int)response.StatusCode);
            return false;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or IOException)
        {
            LogWebhookDeliveryFailed(logger, exception.GetType().Name);
            return false;
        }
    }

    private static string CreateMessage(AlertRecord alert)
    {
        var safeKey = new string(alert.Key.Take(96).Select(character =>
            char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-' or '/' ? character : '_').ToArray());
        return $"NOVAIS boost alert\nType: {alert.Kind}\nSeverity: {alert.Severity}\nKey: {safeKey}";
    }

    private sealed record DiscordMessage(
        [property: JsonPropertyName("content")] string Content,
        [property: JsonPropertyName("allowed_mentions")] DiscordAllowedMentions AllowedMentions);
    private sealed record DiscordAllowedMentions([property: JsonPropertyName("parse")] IReadOnlyList<string> Parse);
    private sealed record TelegramMessage(
        [property: JsonPropertyName("chat_id")] string ChatId,
        [property: JsonPropertyName("text")] string Text);

    [LoggerMessage(EventId = 6020, Level = LogLevel.Warning, Message = "Alert webhook is unavailable because its saved value could not be decrypted.")]
    private static partial void LogWebhookDecryptionFailed(ILogger logger);

    [LoggerMessage(EventId = 6021, Level = LogLevel.Warning, Message = "Alert webhook is unavailable because its saved destination is invalid.")]
    private static partial void LogWebhookDestinationInvalid(ILogger logger);

    [LoggerMessage(EventId = 6022, Level = LogLevel.Warning, Message = "Alert webhook returned HTTP status {StatusCode}.")]
    private static partial void LogWebhookStatus(ILogger logger, int statusCode);

    [LoggerMessage(EventId = 6023, Level = LogLevel.Warning, Message = "Alert webhook delivery failed ({ExceptionType}).")]
    private static partial void LogWebhookDeliveryFailed(ILogger logger, string exceptionType);
}
