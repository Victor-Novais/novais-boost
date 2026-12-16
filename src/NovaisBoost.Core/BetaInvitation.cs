using System.Text.Json;

namespace NovaisBoost.Core;

/// <summary>A beta invitation contains the server base URL and a separate beta access code.</summary>
public sealed record BetaInvitation(string Endpoint, string Code)
{
    public static BetaInvitation Parse(string json)
    {
        string? server = null;
        string? code = null;
        var seenServer = false;
        var seenCode = false;
        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException(Strings.T("beta.inviteInvalid"));
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.NameEquals("server") && !seenServer && property.Value.ValueKind == JsonValueKind.String)
                {
                    server = property.Value.GetString();
                    seenServer = true;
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

        if (!seenServer || !seenCode || !IsValidEndpoint(server) || !IsValidCode(code))
            throw new InvalidDataException(Strings.T("beta.inviteInvalid"));

        return new BetaInvitation(new Uri(server!, UriKind.Absolute).AbsoluteUri, code!);
    }

    /// <summary>
    /// The server compiled into the official release (CI secrets NOVAIS_SERVER_URL and NOVAIS_BETA_CODE). Null for builds
    /// from source without those secrets, or when either value is invalid.
    /// </summary>
    public static BetaInvitation? FromBuiltIn(string? server, string? code) =>
        IsValidEndpoint(server) && IsValidCode(code) ? new BetaInvitation(new Uri(server!, UriKind.Absolute).AbsoluteUri, code!) : null;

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

    /// <summary>Identifies the retired Apps Script receiver so old settings can never send to it again.</summary>
    public static bool IsLegacyAppsScriptEndpoint(string? endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
        (string.Equals(uri.Host, "script.google.com", StringComparison.OrdinalIgnoreCase) ||
         string.Equals(uri.Host, "script.googleusercontent.com", StringComparison.OrdinalIgnoreCase));

    public static bool IsValidCode(string? code) =>
        code is { Length: > 0 and <= 128 } && code.All(character =>
            character is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_');
}
