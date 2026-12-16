using System.Text.Json;
using System.Text.Json.Serialization;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record BetaReportSendResult(bool Succeeded, string? DocumentUrl = null, string? RunId = null,
    string? ErrorCode = null);
internal sealed record PreparedBetaReport(string Endpoint, string Code, string PcName, Guid InstallationId,
    string Json, RunReport Report);

/// <summary>Prepares reports for the consent-gated self-hosted beta API.</summary>
internal static class BetaReportClient
{
    internal static readonly TimeSpan RequestTimeout = ReportServerClient.RequestTimeout;
    private static readonly string[] DataSent =
    [
        "identification", "hardwareAndSystem", "diagnosisBefore", "plan", "protection", "tweakResults",
        "repairs", "diagnosisAfter", "measurement", "errorsAndWarnings", "testerOpinion", "consent"
    ];
    private static readonly JsonSerializerOptions RequestJson = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    internal static BetaReportSendResult Send(AppServices app, RunReport report, HttpMessageHandler? transport = null,
        BetaInstallationTokenStore? tokenStore = null) => ReportServerClient.SendReport(app, report, transport, tokenStore);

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
            return new PreparedBetaReport(beta.Endpoint!, beta.Code!, pcName, installationId,
                JsonSerializer.Serialize(reportToSend, RequestJson), reportToSend);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    internal static BetaReportSendResult SendPrepared(AppServices app, PreparedBetaReport prepared,
        HttpMessageHandler? transport = null, BetaInstallationTokenStore? tokenStore = null) =>
        ReportServerClient.SendPreparedReport(app, prepared, transport, tokenStore);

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
        var safe = RunReportPrivacy.Redact(stamped,
        [
            Environment.UserName,
            Environment.MachineName,
            Environment.UserDomainName,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        ]);

        // These tester-selected identity fields are the only identifying values allowed by the beta consent screen.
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
}
