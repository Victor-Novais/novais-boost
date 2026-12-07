using System.Text.Json;

namespace NovaisBoost.Core;

/// <summary>A beta invitation contains a receiver URL and a separate access code.</summary>
public sealed record BetaInvitation(string Endpoint, string Code)
{
    public static BetaInvitation Parse(string json)
    {
        string? endpoint = null;
        string? code = null;
        var seenEndpoint = false;
        var seenCode = false;
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException(Strings.T("beta.inviteInvalid"));
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.NameEquals("endpoint") && !seenEndpoint && property.Value.ValueKind == JsonValueKind.String)
                {
                    endpoint = property.Value.GetString();
                    seenEndpoint = true;
                }
                else if (property.NameEquals("code") && !seenCode && property.Value.ValueKind == JsonValueKind.String)
                {
                    code = property.Value.GetString();
                    seenCode = true;
                }
                else
                {
                    throw new InvalidDataException(Strings.T("beta.inviteInvalid"));
                }
            }
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(Strings.T("beta.inviteInvalid"), error);
        }

        if (!seenEndpoint || !seenCode || !IsValidEndpoint(endpoint) || !IsValidCode(code))
            throw new InvalidDataException(Strings.T("beta.inviteInvalid"));

        return new BetaInvitation(new Uri(endpoint!, UriKind.Absolute).AbsoluteUri, code!);
    }

    public static bool IsValidEndpoint(string? endpoint) =>
        endpoint is { Length: <= 2048 } && endpoint == endpoint.Trim() &&
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        !string.IsNullOrEmpty(uri.Host) && string.IsNullOrEmpty(uri.UserInfo) &&
        string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment);

    public static bool IsValidCode(string? code) =>
        code is { Length: > 0 and <= 128 } && code.All(character =>
            character is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_');
}
