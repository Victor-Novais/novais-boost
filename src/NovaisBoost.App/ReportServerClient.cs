using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record ReportServerRegistrationRequest(string BetaCode, string InstallationId, string PcName, string AppVersion);
internal sealed record ReportServerRegistrationResponse(string? Token);
internal sealed record ReportServerReportResponse(string? RunId, bool Duplicate);

/// <summary>Consent-gated client for the self-hosted beta API.</summary>
internal static class ReportServerClient
{
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    internal static BetaReportSendResult SendReport(AppServices app, RunReport report, HttpMessageHandler? transport = null,
        BetaInstallationTokenStore? tokenStore = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(report);
        var settings = app.Settings;
        if (!BetaConsentGate.IsAllowed(settings))
            return new(false, ErrorCode: "consent_required");
        var prepared = BetaReportClient.PrepareRequest(settings, report);
        return prepared is null ? new(false, ErrorCode: "identity_unavailable")
            : SendPreparedReport(app, prepared, transport, tokenStore);
    }

    internal static BetaReportSendResult SendPreparedReport(AppServices app, PreparedBetaReport prepared,
        HttpMessageHandler? transport = null, BetaInstallationTokenStore? tokenStore = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(prepared);
        var settings = app.Settings;
        if (!BetaConsentGate.IsAllowed(settings))
            return new(false, ErrorCode: "consent_required");
        var beta = settings.BetaOrDefault;
        if (!string.Equals(beta.Endpoint, prepared.Endpoint, StringComparison.Ordinal) ||
            !string.Equals(beta.Code, prepared.Code, StringComparison.Ordinal) ||
            !string.Equals(beta.PcName, prepared.PcName, StringComparison.Ordinal) ||
            !Guid.TryParseExact(beta.InstallationId, "D", out var currentId) || currentId != prepared.InstallationId)
            return new(false, ErrorCode: "consent_changed");

        try
        {
            var token = GetOrRegisterToken(app, beta, transport, tokenStore, BetaConsentGate.IsAllowed);
            if (token is null)
                return new(false, ErrorCode: "registration_failed");
            if (!BetaConsentGate.IsAllowed(app.Settings))
                return new(false, ErrorCode: "consent_required");
            using var client = CreateClient(transport);
            using var request = CreateAuthenticatedRequest(HttpMethod.Post, Url(prepared.Endpoint, "/v1/reports"), token,
                prepared.Json);
            using var response = client.SendAsync(request).GetAwaiter().GetResult();
            if (IsServerUnavailable(response.StatusCode))
                return ServerUnavailable(app);
            if (!response.IsSuccessStatusCode)
                return Rejected(app, response);

            var result = JsonSerializer.Deserialize<ReportServerReportResponse>(response.Content.ReadAsStringAsync().GetAwaiter().GetResult(), Json);
            if (result is null || string.IsNullOrWhiteSpace(result.RunId))
                return new(false, ErrorCode: "invalid_response");
            app.Log.Info(Strings.T("beta.report.sent"));
            return new(true, RunId: result.RunId);
        }
        catch (JsonException)
        {
            app.Log.Warning(Strings.T("beta.report.failed", "invalid_response"));
            return new(false, ErrorCode: "invalid_response");
        }
        catch (Exception error) when (IsTransportFailure(error))
        {
            app.Log.Info(Strings.T("beta.server.offline"));
            return new(false, ErrorCode: "server_offline");
        }
    }

    internal static bool SendError(AppSettings settings, ErrorReport report, HttpMessageHandler? transport = null,
        BetaInstallationTokenStore? tokenStore = null, IActionLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(report);
        if (!settings.ErrorReportsOrDefault.Enabled || !TryInvitation(settings, out var beta) ||
            !string.Equals(settings.ErrorReportsOrDefault.Endpoint, beta.Endpoint, StringComparison.Ordinal) ||
            !TryIdentity(beta, out var installationId))
            return false;
        return SendProtected(settings, beta, installationId, "/v1/errors", JsonSerializer.Serialize(report, Json),
            current => current.ErrorReportsOrDefault.Enabled, transport, tokenStore, log);
    }

    internal static bool SendCommunityResults(AppSettings settings, IReadOnlyList<CommunityResult> results,
        HttpMessageHandler? transport = null, BetaInstallationTokenStore? tokenStore = null, IActionLog? log = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(results);
        if (!settings.CommunityOrDefault.Enabled || results.Count == 0 || !TryInvitation(settings, out var beta) ||
            !string.Equals(settings.CommunityOrDefault.Endpoint, beta.Endpoint, StringComparison.Ordinal) ||
            !TryIdentity(beta, out var installationId))
            return false;
        return SendProtected(settings, beta, installationId, "/v1/community/results", JsonSerializer.Serialize(results, Json),
            current => current.CommunityOrDefault.Enabled, transport, tokenStore, log);
    }

    internal static bool TestHealth(string? server, HttpMessageHandler? transport = null)
    {
        if (!BetaInvitation.IsValidEndpoint(server))
            return false;
        try
        {
            using var client = CreateClient(transport);
            using var response = client.GetAsync(Url(server!, "/health")).GetAwaiter().GetResult();
            return response.IsSuccessStatusCode;
        }
        catch (Exception error) when (IsTransportFailure(error))
        {
            return false;
        }
    }

    internal static void DeleteInstallation(BetaSettings beta, BetaInstallationTokenStore tokenStore,
        HttpMessageHandler? transport = null)
    {
        ArgumentNullException.ThrowIfNull(beta);
        ArgumentNullException.ThrowIfNull(tokenStore);
        if (!TryIdentity(beta, out var installationId) || tokenStore.Read(beta.Endpoint!, installationId) is not { } token)
            throw new InvalidOperationException("No registered installation token is available.");
        using var client = CreateClient(transport);
        using var request = CreateAuthenticatedRequest(HttpMethod.Delete, Url(beta.Endpoint!, "/v1/installations/me"), token.Value);
        using var response = client.SendAsync(request).GetAwaiter().GetResult();
        if (IsServerUnavailable(response.StatusCode))
            throw new HttpRequestException(Strings.T("beta.server.offline"));
        response.EnsureSuccessStatusCode();
        tokenStore.Delete();
    }

    private static bool SendProtected(AppSettings settings, BetaSettings beta, string installationId, string path,
        string body, Func<AppSettings, bool> consentAllowed, HttpMessageHandler? transport,
        BetaInstallationTokenStore? tokenStore, IActionLog? log)
    {
        try
        {
            var token = GetOrRegisterToken(settings, beta, installationId, transport, tokenStore, consentAllowed);
            if (token is null)
                return false;
            if (!consentAllowed(settings))
                return false;
            using var client = CreateClient(transport);
            using var request = CreateAuthenticatedRequest(HttpMethod.Post, Url(beta.Endpoint!, path), token, body);
            using var response = client.SendAsync(request).GetAwaiter().GetResult();
            if (IsServerUnavailable(response.StatusCode))
            {
                log?.Info(Strings.T("beta.server.offline"));
                return false;
            }
            if (!response.IsSuccessStatusCode)
            {
                log?.Warning(Strings.T("beta.report.failed", ErrorCode(response)));
                return false;
            }
            return true;
        }
        catch (Exception error) when (IsTransportFailure(error))
        {
            log?.Info(Strings.T("beta.server.offline"));
            return false;
        }
    }

    private static string? GetOrRegisterToken(AppServices app, BetaSettings beta, HttpMessageHandler? transport,
        BetaInstallationTokenStore? tokenStore, Func<AppSettings, bool> consentAllowed)
    {
        if (!TryIdentity(beta, out var installationId) || !BetaInvitation.IsValidEndpoint(beta.Endpoint) ||
            !BetaInvitation.IsValidCode(beta.Code))
            return null;
        var store = tokenStore ?? new BetaInstallationTokenStore(BetaInstallationTokenStore.DefaultPath);
        if (store.Read(beta.Endpoint!, installationId) is { } saved)
            return saved.Value;
        return Register(app.Settings, beta, installationId, transport, store, consentAllowed);
    }

    private static string? GetOrRegisterToken(AppSettings settings, BetaSettings beta, string installationId,
        HttpMessageHandler? transport, BetaInstallationTokenStore? tokenStore, Func<AppSettings, bool> consentAllowed)
    {
        var store = tokenStore ?? new BetaInstallationTokenStore(BetaInstallationTokenStore.DefaultPath);
        if (store.Read(beta.Endpoint!, installationId) is { } saved)
            return saved.Value;
        return Register(settings, beta, installationId, transport, store, consentAllowed);
    }

    private static string? Register(AppSettings latestSettings, BetaSettings beta, string installationId,
        HttpMessageHandler? transport, BetaInstallationTokenStore store, Func<AppSettings, bool> consentAllowed)
    {
        if (!consentAllowed(latestSettings))
            return null;
        var requestBody = JsonSerializer.Serialize(new ReportServerRegistrationRequest(beta.Code!, installationId,
            beta.PcName!, Program.Version), Json);
        using var client = CreateClient(transport);
        using var request = new HttpRequestMessage(HttpMethod.Post, Url(beta.Endpoint!, "/v1/installations"))
        {
            Content = new StringContent(requestBody, Encoding.UTF8, "application/json")
        };
        using var response = client.SendAsync(request).GetAwaiter().GetResult();
        if (IsServerUnavailable(response.StatusCode))
            throw new HttpRequestException(Strings.T("beta.server.offline"));
        if (!response.IsSuccessStatusCode)
            return null;
        var registration = JsonSerializer.Deserialize<ReportServerRegistrationResponse>(response.Content.ReadAsStringAsync().GetAwaiter().GetResult(), Json);
        if (registration?.Token is not { Length: > 0 and <= 256 } value)
            return null;
        store.Save(new BetaInstallationToken(beta.Endpoint!, installationId, value));
        return value;
    }

    private static bool TryInvitation(AppSettings settings, out BetaSettings beta)
    {
        beta = settings.BetaOrDefault;
        return BetaInvitation.IsValidEndpoint(beta.Endpoint) && !BetaInvitation.IsLegacyAppsScriptEndpoint(beta.Endpoint) &&
            BetaInvitation.IsValidCode(beta.Code);
    }

    private static bool TryIdentity(BetaSettings beta, out string installationId)
    {
        installationId = beta.InstallationId ?? "";
        return BetaInvitation.IsValidEndpoint(beta.Endpoint) && PcNamePolicy.IsValid(beta.PcName) &&
            Guid.TryParseExact(installationId, "D", out var parsed) && parsed != Guid.Empty;
    }

    private static HttpClient CreateClient(HttpMessageHandler? transport)
    {
        var client = transport is null ? new HttpClient() : new HttpClient(transport, disposeHandler: false);
        client.Timeout = RequestTimeout;
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"NOVAIS-boost/{Program.Version}");
        return client;
    }

    private static HttpRequestMessage CreateAuthenticatedRequest(HttpMethod method, string url,
        string token, string? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        return request;
    }

    private static string Url(string server, string path) => server.TrimEnd('/') + path;
    private static bool IsServerUnavailable(HttpStatusCode status) => (int)status is 502 or 503 or 530;
    private static bool IsTransportFailure(Exception error) => error is HttpRequestException or TaskCanceledException;

    private static BetaReportSendResult ServerUnavailable(AppServices app)
    {
        app.Log.Info(Strings.T("beta.server.offline"));
        return new(false, ErrorCode: "server_offline");
    }

    private static BetaReportSendResult Rejected(AppServices app, HttpResponseMessage response)
    {
        var errorCode = ErrorCode(response);
        app.Log.Warning(Strings.T("beta.report.failed", errorCode));
        return new(false, ErrorCode: errorCode);
    }

    private static string ErrorCode(HttpResponseMessage response)
    {
        try
        {
            using var json = JsonDocument.Parse(response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            var type = json.RootElement.TryGetProperty("type", out var typeValue) ? typeValue.GetString() : null;
            return type is not null && Uri.TryCreate(type, UriKind.Absolute, out var uri)
                ? uri.Segments.Last().Trim('/') : "receiver_rejected";
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            return "receiver_rejected";
        }
    }
}
