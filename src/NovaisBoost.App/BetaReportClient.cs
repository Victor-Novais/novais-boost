using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record BetaReportSendResult(bool Succeeded, string? DocumentUrl = null, string? RunId = null,
    string? ErrorCode = null);
internal sealed record PreparedBetaReport(string Endpoint, string Code, string PcName, Guid InstallationId,
    string Json, RunReport Report);

/// <summary>Sends an opted-in, redacted run report to the receiver in the current beta invitation.</summary>
internal static class BetaReportClient
{
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);
    private static readonly string[] DataSent =
    [
        "identification", "hardwareAndSystem", "diagnosisBefore", "plan", "protection", "tweakResults",
        "repairs", "diagnosisAfter", "measurement", "errorsAndWarnings", "testerOpinion", "consent"
    ];
    private static readonly JsonSerializerOptions RequestJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
    private static readonly JsonSerializerOptions ResponseJson = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> ReceiverErrors =
    [
        "invalid_request", "invalid_json", "payload_too_large", "receiver_not_configured", "invalid_report",
        "invalid_report_schema", "receiver_busy", "daily_limit_reached", "receiver_error"
    ];

    internal static BetaReportSendResult Send(AppServices app, RunReport report, HttpMessageHandler? transport = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(report);

        var settings = app.Settings;
        if (!BetaConsentGate.IsAllowed(settings))
            return new(false, ErrorCode: "consent_required");
        var prepared = PrepareRequest(settings, report);
        return prepared is null
            ? new(false, ErrorCode: "identity_unavailable")
            : SendPrepared(app, prepared, transport);
    }

    internal static RunReport? PrepareForQueue(AppSettings settings, RunReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var beta = settings.BetaOrDefault;
        if (!BetaConsentGate.IsAllowed(settings) || !TryIdentity(beta, out var pcName, out var installationId) ||
            report.Identification.InstallationId is { } existingId && existingId != installationId)
            return null;
        return RedactReport(report, pcName, installationId, queued: true);
    }

    internal static PreparedBetaReport? PrepareRequest(AppSettings settings, RunReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var beta = settings.BetaOrDefault;
        if (!BetaConsentGate.IsAllowed(settings) || !TryIdentity(beta, out var pcName, out var installationId) ||
            report.Identification.InstallationId is { } existingId && existingId != installationId)
            return null;

        try
        {
            var reportToSend = RedactReport(report, pcName, installationId, queued: false);
            var requestBody = JsonSerializer.Serialize(new
            {
                action = "report",
                schemaVersion = RunReport.CurrentSchemaVersion,
                installationId = installationId.ToString("D"),
                pcName,
                code = beta.Code,
                report = reportToSend
            }, RequestJson);
            return new PreparedBetaReport(beta.Endpoint!, beta.Code!, pcName, installationId, requestBody, reportToSend);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    internal static BetaReportSendResult SendPrepared(AppServices app, PreparedBetaReport prepared,
        HttpMessageHandler? transport = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(prepared);

        var settings = app.Settings;
        var beta = settings.BetaOrDefault;
        if (!BetaConsentGate.IsAllowed(settings))
            return new(false, ErrorCode: "consent_required");
        if (!string.Equals(beta.Endpoint, prepared.Endpoint, StringComparison.Ordinal) ||
            !string.Equals(beta.Code, prepared.Code, StringComparison.Ordinal) ||
            !string.Equals(beta.PcName, prepared.PcName, StringComparison.Ordinal) ||
            !Guid.TryParseExact(beta.InstallationId, "D", out var currentId) || currentId != prepared.InstallationId)
            return new(false, ErrorCode: "consent_changed");

        try
        {
            using var client = transport is null
                ? new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
                : new HttpClient(transport, disposeHandler: false);
            client.Timeout = RequestTimeout;
            using var request = new HttpRequestMessage(HttpMethod.Post, prepared.Endpoint)
            {
                Content = new StringContent(prepared.Json, Encoding.UTF8, new MediaTypeHeaderValue("application/json"))
            };

            HttpResponseMessage? received = null;
            var madeRequest = BetaConsentGate.RunIfAllowed(settings, () =>
                received = BetaReportHttp.SendWithAppsScriptRedirect(client, request, new Uri(prepared.Endpoint, UriKind.Absolute)));
            if (!madeRequest || received is null)
                return new(false, ErrorCode: "consent_required");

            using (received)
            {
                var responseText = received.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                if (!received.IsSuccessStatusCode)
                {
                    BetaReportResponse? rejectedResponse = null;
                    try { rejectedResponse = JsonSerializer.Deserialize<BetaReportResponse>(responseText, ResponseJson); }
                    catch (JsonException) { }
                    var errorCode = rejectedResponse?.Error is { } receivedError && ReceiverErrors.Contains(receivedError)
                        ? receivedError : "receiver_rejected";
                    app.Log.Warning(Strings.T("beta.report.failed", errorCode));
                    return new(false, ErrorCode: errorCode);
                }
                var response = JsonSerializer.Deserialize<BetaReportResponse>(responseText, ResponseJson);
                if (response?.Ok != true || response.DocumentUrl is { } documentUrl && !IsSafeDocumentUrl(documentUrl))
                {
                    var errorCode = response?.Error is { } receivedError && ReceiverErrors.Contains(receivedError)
                        ? receivedError : "invalid_response";
                    app.Log.Warning(Strings.T("beta.report.failed", errorCode));
                    return new(false, ErrorCode: errorCode);
                }

                app.Log.Info(Strings.T("beta.report.sent"));
                return new(true, response.DocumentUrl, response.RunId);
            }
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException or
                                      InvalidOperationException or ArgumentException or UriFormatException)
        {
            app.Log.Warning(Strings.T("beta.report.failed", error.GetType().Name));
            return new(false, ErrorCode: "transport_failed");
        }
    }

    private static RunReport RedactReport(RunReport report, string pcName, Guid installationId, bool queued)
    {
        var stamped = report with
        {
            Identification = report.Identification with
            {
                PcName = pcName,
                InstallationId = installationId
            },
            Consent = queued
                ? new RunReportConsent(true, [], null, null)
                : new RunReportConsent(true, DataSent, DateTimeOffset.UtcNow, null)
        };
        var safe = RunReportPrivacyRedactor.Redact(stamped,
        [
            Environment.UserName,
            Environment.MachineName,
            Environment.UserDomainName,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        ]);

        // These are the tester-selected identity fields explicitly allowed by the beta consent screen.
        return safe with
        {
            Identification = safe.Identification with
            {
                PcName = pcName,
                InstallationId = installationId
            }
        };
    }

    private static bool TryIdentity(BetaSettings beta, out string pcName, out Guid installationId)
    {
        pcName = beta.PcName ?? "";
        if (PcNamePolicy.IsValid(pcName) && Guid.TryParseExact(beta.InstallationId, "D", out installationId) &&
            installationId != Guid.Empty)
            return true;
        installationId = Guid.Empty;
        return false;
    }

    private static bool IsSafeDocumentUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        string.Equals(uri.Host, "docs.google.com", StringComparison.OrdinalIgnoreCase) &&
        uri.AbsolutePath.StartsWith("/document/d/", StringComparison.Ordinal) &&
        string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Fragment);

    private sealed record BetaReportResponse(bool Ok, string? DocumentUrl, string? RunId, string? Error);
}

/// <summary>Only follows the one response redirect used by Apps Script ContentService; never resends the report body.</summary>
internal static class BetaReportHttp
{
    internal static HttpResponseMessage SendWithAppsScriptRedirect(HttpClient client, HttpRequestMessage request, Uri endpoint)
    {
        var response = client.SendAsync(request).GetAwaiter().GetResult();
        if (response.StatusCode != HttpStatusCode.Found ||
            !string.Equals(endpoint.Host, "script.google.com", StringComparison.OrdinalIgnoreCase) ||
            response.Headers.Location is not { } location)
            return response;

        var destination = location.IsAbsoluteUri ? location : new Uri(endpoint, location);
        if (destination.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(destination.Host, "script.googleusercontent.com", StringComparison.OrdinalIgnoreCase))
            return response;

        response.Dispose();
        using var redirectRequest = new HttpRequestMessage(HttpMethod.Get, destination);
        return client.SendAsync(redirectRequest).GetAwaiter().GetResult();
    }
}
