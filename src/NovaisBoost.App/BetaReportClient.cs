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
        "invalid_request", "payload_too_large", "receiver_not_configured", "invalid_report",
        "invalid_report_schema", "receiver_busy", "daily_limit_reached", "receiver_error"
    ];

    internal static BetaReportSendResult Send(AppServices app, RunReport report, HttpMessageHandler? transport = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(report);

        var settings = app.Settings;
        var beta = settings.BetaOrDefault;
        if (!BetaConsentGate.IsAllowed(settings))
            return new(false, ErrorCode: "consent_required");
        if (!PcNamePolicy.IsValid(beta.PcName) || !Guid.TryParseExact(beta.InstallationId, "D", out var installationId) ||
            installationId == Guid.Empty)
            return new(false, ErrorCode: "identity_unavailable");

        try
        {
            var reportToSend = PrepareReport(report, beta.PcName!, installationId);
            var requestBody = JsonSerializer.Serialize(new
            {
                action = "report",
                schemaVersion = RunReport.CurrentSchemaVersion,
                installationId = installationId.ToString("D"),
                pcName = beta.PcName,
                code = beta.Code,
                report = reportToSend
            }, RequestJson);

            using var client = transport is null
                ? new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
                : new HttpClient(transport, disposeHandler: false);
            client.Timeout = RequestTimeout;
            using var request = new HttpRequestMessage(HttpMethod.Post, beta.Endpoint)
            {
                Content = new StringContent(requestBody, Encoding.UTF8, new MediaTypeHeaderValue("application/json"))
            };

            HttpResponseMessage? received = null;
            var madeRequest = BetaConsentGate.RunIfAllowed(settings, () =>
                received = BetaReportHttp.SendWithAppsScriptRedirect(client, request, new Uri(beta.Endpoint!, UriKind.Absolute)));
            if (!madeRequest || received is null)
                return new(false, ErrorCode: "consent_required");

            using (received)
            {
                if (!received.IsSuccessStatusCode)
                {
                    app.Log.Warning(Strings.T("beta.report.failed", $"HTTP {(int)received.StatusCode}"));
                    return new(false, ErrorCode: "receiver_rejected");
                }

                var responseText = received.Content.ReadAsStringAsync().GetAwaiter().GetResult();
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

    private static RunReport PrepareReport(RunReport report, string pcName, Guid installationId)
    {
        var stamped = report with
        {
            Identification = report.Identification with
            {
                PcName = pcName,
                InstallationId = installationId
            },
            Consent = new RunReportConsent(true, DataSent, DateTimeOffset.UtcNow, null)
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
