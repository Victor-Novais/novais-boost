namespace NovaisBoost.Server.Api.Webhooks;

public enum WebhookProvider
{
    Discord,
    Telegram
}

public static class WebhookEndpointParser
{
    public static bool TryParse(string value, out Uri? uri, out WebhookProvider provider, out string? telegramChatId)
    {
        uri = null;
        provider = default;
        telegramChatId = null;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var parsed)
            || parsed.Scheme != Uri.UriSchemeHttps
            || !parsed.IsDefaultPort
            || !string.IsNullOrEmpty(parsed.UserInfo)
            || !string.IsNullOrEmpty(parsed.Fragment)
            || value.Contains('%', StringComparison.Ordinal)
            || value.Contains('#', StringComparison.Ordinal))
        {
            return false;
        }

        var path = parsed.AbsolutePath;
        if (path.Contains('%', StringComparison.Ordinal))
        {
            return false;
        }

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var discord = parsed.Host.Equals("discord.com", StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrEmpty(parsed.Query)
            && !value.Contains('?', StringComparison.Ordinal)
            && segments.Length == 4
            && segments[0] == "api"
            && segments[1] == "webhooks"
            && IsAsciiDigits(segments[2], 1, 25)
            && IsTokenSegment(segments[3], 8, 256, allowDot: true)
            && path == $"/api/webhooks/{segments[2]}/{segments[3]}";
        if (discord)
        {
            uri = parsed;
            provider = WebhookProvider.Discord;
            return true;
        }

        if (!parsed.Host.Equals("api.telegram.org", StringComparison.OrdinalIgnoreCase)
            || segments.Length != 2
            || !segments[0].StartsWith("bot", StringComparison.Ordinal)
            || !IsTelegramBotToken(segments[0].AsSpan(3))
            || segments[1] != "sendMessage"
            || path != $"/{segments[0]}/sendMessage"
            || !TryReadTelegramChatId(parsed.Query, out var chatId))
        {
            return false;
        }

        uri = parsed;
        provider = WebhookProvider.Telegram;
        telegramChatId = chatId;
        return true;
    }

    private static bool TryReadTelegramChatId(string query, out string? chatId)
    {
        chatId = null;
        const string prefix = "?chat_id=";
        if (!query.StartsWith(prefix, StringComparison.Ordinal) || query.Length == prefix.Length)
        {
            return false;
        }

        var value = query[prefix.Length..];
        if (value.Length > 64 || value.Contains('%', StringComparison.Ordinal) || value.Contains('&', StringComparison.Ordinal))
        {
            return false;
        }

        if (value.StartsWith('@'))
        {
            if (value.Length is < 6 or > 33 || !IsTokenSegment(value.AsSpan(1), 5, 32, allowDot: false))
            {
                return false;
            }
        }
        else if (value.StartsWith('-'))
        {
            if (!IsAsciiDigits(value.AsSpan(1), 1, 20))
            {
                return false;
            }
        }
        else if (!IsAsciiDigits(value, 1, 20))
        {
            return false;
        }

        chatId = value;
        return true;
    }

    private static bool IsTelegramBotToken(ReadOnlySpan<char> token)
    {
        var separator = token.IndexOf(':');
        return separator > 0
            && IsAsciiDigits(token[..separator], 1, 20)
            && IsTokenSegment(token[(separator + 1)..], 20, 128, allowDot: false);
    }

    private static bool IsAsciiDigits(ReadOnlySpan<char> value, int minimumLength, int maximumLength) =>
        value.Length >= minimumLength && value.Length <= maximumLength && value.IndexOfAnyExceptInRange('0', '9') < 0;

    private static bool IsTokenSegment(ReadOnlySpan<char> value, int minimumLength, int maximumLength, bool allowDot)
    {
        if (value.Length < minimumLength || value.Length > maximumLength)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (char.IsAsciiLetterOrDigit(character) || character is '_' or '-' || allowDot && character == '.')
            {
                continue;
            }

            return false;
        }

        return true;
    }
}
