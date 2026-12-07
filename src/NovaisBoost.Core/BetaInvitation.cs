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

    /// <summary>
    /// The receiver compiled into the official release (CI secrets NOVAIS_BETA_ENDPOINT and NOVAIS_BETA_CODE). Null for builds
    /// from source without those secrets, or when either value is invalid.
    /// </summary>
    public static BetaInvitation? FromBuiltIn(string? endpoint, string? code) =>
        IsValidEndpoint(endpoint) && IsValidCode(code) ? new BetaInvitation(new Uri(endpoint!, UriKind.Absolute).AbsoluteUri, code!) : null;

    /// <summary>
    /// Settings with the built-in receiver when the PC has none yet. An invitation imported with --beta-convite, or an earlier
    /// answer to the consent screen, is never replaced. Consent is not given here: the tester is still asked once.
    /// </summary>
    public static AppSettings? WithBuiltIn(AppSettings settings, BetaInvitation? builtIn)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var beta = settings.BetaOrDefault;
        if (builtIn is null || !string.IsNullOrWhiteSpace(beta.Endpoint) || !string.IsNullOrWhiteSpace(beta.Code) || beta.Prompted)
            return null;
        return settings with
        {
            Beta = beta with { Endpoint = builtIn.Endpoint, Code = builtIn.Code, Enabled = false, Prompted = false, ConsentEndpoint = null }
        };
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
