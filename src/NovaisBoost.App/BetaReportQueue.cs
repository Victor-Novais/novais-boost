using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal sealed record BetaQueuedReport(string Path, DateTimeOffset QueuedAt, int Attempts,
    DateTimeOffset NextAttemptAt, RunReport Report);

/// <summary>Stores only redacted reports locally and retries them after a fresh review on the next interactive opening.</summary>
internal static class BetaReportQueue
{
    internal static readonly TimeSpan Retention = TimeSpan.FromDays(30);
    internal static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(10), TimeSpan.FromHours(1), TimeSpan.FromHours(6), TimeSpan.FromHours(24)
    ];
    private const int SchemaVersion = 2;
    private static readonly object RetryLock = new();
    private static bool _retryScheduled;
    private static bool _sendWorkerRunning;
    private static DateTimeOffset _lastGuardianRetryCheck = DateTimeOffset.MinValue;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    internal static bool Enqueue(AppServices app, RunReport report, DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(report);
        if (!HasRequiredSections(report))
        {
            app.Log.Warning(Strings.T("beta.queue.invalidRemoved"));
            return false;
        }
        RunReport? safeReport;
        try
        {
            safeReport = BetaReportClient.PrepareForQueue(app.Settings, report);
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
        {
            app.Log.Warning(Strings.T("beta.queue.failed", error.GetType().Name));
            return false;
        }
        if (safeReport is null)
            return false;
        if (RunReportValidator.Validate(safeReport).Count > 0)
        {
            app.Log.Warning(Strings.T("beta.queue.invalidRemoved"));
            return false;
        }

        var directory = DirectoryPath(app);
        var queuedAt = (now ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var fileName = queuedAt.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) +
            "-" + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) + ".json";
        var path = Path.Combine(directory, fileName);
        var temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(directory);
            var envelope = new QueueEnvelope(SchemaVersion, queuedAt, safeReport, Attempts: 0, NextAttemptAt: queuedAt);
            File.WriteAllText(temporary, JsonSerializer.Serialize(envelope, Json), new UTF8Encoding(false));
            File.Move(temporary, path);
            app.Log.Info(Strings.T("beta.queue.queued"));
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            app.Log.Warning(Strings.T("beta.queue.failed", error.GetType().Name));
            return false;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                try { File.Delete(temporary); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    internal static void UpdatePending(AppServices app, RunReport report)
    {
        RunReport? safeReport;
        try
        {
            safeReport = HasRequiredSections(report) ? BetaReportClient.PrepareForQueue(app.Settings, report) : null;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException)
        {
            app.Log.Warning(Strings.T("beta.queue.failed", error.GetType().Name));
            return;
        }
        if (safeReport is null)
            return;
        if (RunReportValidator.Validate(safeReport).Count > 0)
        {
            app.Log.Warning(Strings.T("beta.queue.invalidRemoved"));
            return;
        }
        foreach (var item in LoadPending(app).Where(item =>
                     item.Report.Identification.StartedAt == report.Identification.StartedAt &&
                     string.Equals(item.Report.Identification.AppVersion, report.Identification.AppVersion, StringComparison.Ordinal)))
        {
            var temporary = item.Path + ".tmp";
            try
            {
                var envelope = new QueueEnvelope(SchemaVersion, item.QueuedAt, safeReport, item.Attempts, item.NextAttemptAt);
                File.WriteAllText(temporary, JsonSerializer.Serialize(envelope, Json), new UTF8Encoding(false));
                File.Move(temporary, item.Path, overwrite: true);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
            {
                app.Log.Warning(Strings.T("beta.queue.failed", error.GetType().Name));
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    try { File.Delete(temporary); }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
                }
            }
        }
    }

    internal static IReadOnlyList<BetaQueuedReport> LoadPending(AppServices app, DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        var directory = DirectoryPath(app);
        if (!Directory.Exists(directory))
            return [];

        var currentTime = (now ?? DateTimeOffset.UtcNow).ToUniversalTime();
        string[] paths;
        try
        {
            paths = Directory.EnumerateFiles(directory, "*.json").Order(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            app.Log.Warning(Strings.T("beta.queue.failed", error.GetType().Name));
            return [];
        }

        var pending = new List<BetaQueuedReport>();
        foreach (var path in paths)
        {
            try
            {
                var envelope = JsonSerializer.Deserialize<QueueEnvelope>(File.ReadAllText(path), Json);
                if (envelope is null || envelope.SchemaVersion is not (1 or SchemaVersion) || envelope.QueuedAt == default ||
                    envelope.Attempts < 0 || envelope.Report is null || !HasRequiredSections(envelope.Report) ||
                    RunReportValidator.Validate(envelope.Report).Count > 0)
                {
                    RemoveFile(path);
                    app.Log.Warning(Strings.T("beta.queue.invalidRemoved"));
                    continue;
                }

                var queuedAt = envelope.QueuedAt.ToUniversalTime();
                if (currentTime - queuedAt >= Retention)
                {
                    RemoveFile(path);
                    app.Log.Info(Strings.T("beta.queue.expired"));
                    continue;
                }
                var nextAttemptAt = envelope.NextAttemptAt?.ToUniversalTime() ?? queuedAt;
                pending.Add(new BetaQueuedReport(path, queuedAt, envelope.Attempts, nextAttemptAt, envelope.Report));
            }
            catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
            {
                try { RemoveFile(path); }
                catch (Exception removeError) when (removeError is IOException or UnauthorizedAccessException) { }
                app.Log.Warning(Strings.T("beta.queue.invalidRemoved"));
            }
        }
        return pending.OrderBy(item => item.QueuedAt).ToArray();
    }

    internal static async Task RetryPendingAsync(AppServices app, Func<string, string, Task<bool>> confirm,
        HttpMessageHandler? transport = null, DateTimeOffset? now = null,
        BetaInstallationTokenStore? tokenStore = null)
    {
        var approved = await ApproveAsync(app, confirm, now).ConfigureAwait(true);
        if (approved.Count > 0)
            ScheduleSends(app, approved, transport, tokenStore);
    }

    internal static void ScheduleRetry(AppServices app, HttpMessageHandler? transport = null,
        bool fromGuardian = false, DateTimeOffset? now = null, BetaInstallationTokenStore? tokenStore = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        var currentTime = (now ?? DateTimeOffset.UtcNow).ToUniversalTime();
        lock (RetryLock)
        {
            if (_sendWorkerRunning || _retryScheduled ||
                fromGuardian && currentTime - _lastGuardianRetryCheck < TimeSpan.FromMinutes(1))
                return;
            if (fromGuardian)
                _lastGuardianRetryCheck = currentTime;
            _retryScheduled = true;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                var approved = await ApproveAsync(app, BuiltInBeta.ApproveAutomatically, currentTime).ConfigureAwait(false);
                lock (RetryLock)
                {
                    if (approved.Count == 0)
                        return;
                    _sendWorkerRunning = true;
                }
                foreach (var (item, prepared) in approved)
                    SendQueuedSafely(app, item, prepared, transport, tokenStore);
            }
            finally
            {
                lock (RetryLock)
                {
                    _retryScheduled = false;
                    _sendWorkerRunning = false;
                }
            }
        });
    }

    /// <summary>
    /// Offers the queued reports right after a run and waits for each send, so the tester sees the result before the app
    /// exits (a command such as --otimizar would end the process before a background send finished).
    /// </summary>
    internal static IReadOnlyList<BetaReportSendResult> SendPendingNow(AppServices app, Func<string, string, Task<bool>> confirm,
        HttpMessageHandler? transport = null, DateTimeOffset? now = null,
        BetaInstallationTokenStore? tokenStore = null)
    {
        var results = new List<BetaReportSendResult>();
        foreach (var (item, prepared) in ApproveAsync(app, confirm, now).GetAwaiter().GetResult())
        {
            try
            {
                results.Add(SendQueued(app, item, prepared, transport, now, tokenStore));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                app.Log.Warning(Strings.T("beta.queue.failed", error.GetType().Name));
                results.Add(new(false, ErrorCode: error.GetType().Name));
            }
        }
        return results;
    }

    /// <summary>
    /// Shown after every interactive run: once the tester consented, the report is sent automatically and the result is shown;
    /// otherwise one line says why it stays on this PC.
    /// </summary>
    internal static void OfferAfterRun(AppServices app, HttpMessageHandler? transport = null,
        BetaInstallationTokenStore? tokenStore = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        var state = BetaReadiness.Check(app.Settings);
        if (state == BetaReadinessState.NoInvitation)
            return;
        if (state != BetaReadinessState.Ready)
        {
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("beta.afterRun.notSent", Strings.T(BetaReadiness.TextKey(state))))}[/]");
            return;
        }
        foreach (var result in SendPendingNow(app, BuiltInBeta.ApproveAutomatically, transport,
                     tokenStore: tokenStore))
        {
            var message = result.Succeeded
                ? Strings.T("beta.afterRun.sent", result.RunId ?? "-")
                : result.ErrorCode == "server_offline"
                    ? Strings.T("beta.server.offline")
                    : Strings.T("beta.afterRun.failed", result.ErrorCode ?? "-");
            AnsiConsole.MarkupLine(result.ErrorCode == "server_offline"
                ? $"[grey]{Markup.Escape(message)}[/]"
                : result.Succeeded
                    ? $"[green]{Markup.Escape(message)}[/]"
                    : $"[yellow]{Markup.Escape(message)}[/]");
        }
    }

    private static async Task<IReadOnlyList<(BetaQueuedReport Item, PreparedBetaReport Prepared)>> ApproveAsync(AppServices app,
        Func<string, string, Task<bool>> confirm, DateTimeOffset? now = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(confirm);
        var approved = new List<(BetaQueuedReport Item, PreparedBetaReport Prepared)>();
        var currentTime = (now ?? DateTimeOffset.UtcNow).ToUniversalTime();
        var pending = LoadPending(app, currentTime).Where(item => item.NextAttemptAt <= currentTime).ToArray();
        if (pending.Length == 0 || !BetaConsentGate.IsAllowed(app.Settings))
            return approved;

        foreach (var item in pending)
        {
            var settings = app.Settings;
            if (!BetaConsentGate.IsAllowed(settings))
                return approved;
            var prepared = BetaReportClient.PrepareRequest(settings, item.Report);
            if (prepared is null)
                continue;

            var summary = Summary(item.Report, settings.BetaOrDefault.Endpoint!);
            if (await confirm(summary, prepared.Json).ConfigureAwait(true))
                approved.Add((item, prepared));
        }
        return approved;
    }

    /// <summary>Number of reports waiting in the local queue (for --beta-status).</summary>
    internal static int PendingCount(AppServices app) => LoadPending(app).Count;

    internal static BetaReportSendResult SendQueued(AppServices app, BetaQueuedReport item, PreparedBetaReport prepared,
        HttpMessageHandler? transport = null, DateTimeOffset? now = null,
        BetaInstallationTokenStore? tokenStore = null)
    {
        var currentTime = (now ?? DateTimeOffset.UtcNow).ToUniversalTime();
        if (item.NextAttemptAt > currentTime)
            return new(false, ErrorCode: "retry_not_due");
        var result = BetaReportClient.SendPrepared(app, prepared, transport, tokenStore);
        if (!result.Succeeded)
        {
            if (result.ErrorCode is not ("consent_required" or "consent_changed"))
            {
                var attempts = item.Attempts + 1;
                var delay = RetryDelays[Math.Min(attempts - 1, RetryDelays.Length - 1)];
                SaveEnvelope(app, item, attempts, currentTime.Add(delay));
            }
            return result;
        }
        try
        {
            RemoveFile(item.Path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            app.Log.Warning(Strings.T("beta.queue.removeFailed", error.GetType().Name));
        }
        return result;
    }

    private static void ScheduleSends(AppServices app, IReadOnlyList<(BetaQueuedReport Item, PreparedBetaReport Prepared)> approved,
        HttpMessageHandler? transport, BetaInstallationTokenStore? tokenStore)
    {
        lock (RetryLock)
        {
            if (_sendWorkerRunning)
                return;
            _sendWorkerRunning = true;
        }
        _ = Task.Run(() =>
        {
            try
            {
                foreach (var (item, prepared) in approved)
                {
                    SendQueuedSafely(app, item, prepared, transport, tokenStore);
                }
            }
            finally
            {
                lock (RetryLock)
                    _sendWorkerRunning = false;
            }
        });
    }

    private static void SendQueuedSafely(AppServices app, BetaQueuedReport item, PreparedBetaReport prepared,
        HttpMessageHandler? transport, BetaInstallationTokenStore? tokenStore)
    {
        try
        {
            SendQueued(app, item, prepared, transport, tokenStore: tokenStore);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            app.Log.Warning(Strings.T("beta.queue.failed", error.GetType().Name));
        }
    }

    private static void SaveEnvelope(AppServices app, BetaQueuedReport item, int attempts, DateTimeOffset nextAttemptAt)
    {
        var temporary = item.Path + ".tmp";
        try
        {
            var envelope = new QueueEnvelope(SchemaVersion, item.QueuedAt, item.Report, attempts, nextAttemptAt);
            File.WriteAllText(temporary, JsonSerializer.Serialize(envelope, Json), new UTF8Encoding(false));
            File.Move(temporary, item.Path, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            app.Log.Warning(Strings.T("beta.queue.failed", error.GetType().Name));
        }
        finally
        {
            if (File.Exists(temporary))
            {
                try { File.Delete(temporary); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    private static string Summary(RunReport report, string endpoint) => Strings.T("beta.queue.summary",
        report.Identification.PcName ?? Strings.T("beta.pcNameSuggested"),
        report.Identification.StartedAt.ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture),
        report.TweakResults.Count,
        Strings.T(report.Identification.Mode == RunReportMode.Apply ? "runReport.value.apply" : "runReport.value.simulation"),
        endpoint);

    private static string DirectoryPath(AppServices app) => Path.Combine(app.DataDirectory, "beta", "fila");

    private static bool HasRequiredSections(RunReport report) => report.SchemaVersion == RunReport.CurrentSchemaVersion &&
        report.Identification is not null && report.HardwareAndSystem is not null && report.HardwareAndSystem.Gpus is not null &&
        report.HardwareAndSystem.StorageDevices is not null && report.HardwareAndSystem.Displays is not null &&
        report.HardwareAndSystem.AntiCheatsDetected is not null && report.DiagnosisBefore is not null &&
        report.DiagnosisBefore.Problems is not null && report.DiagnosisBefore.KeyMetrics is not null &&
        report.DiagnosisBefore.ResolvedProblems is not null && report.DiagnosisBefore.ContinuingProblems is not null &&
        report.DiagnosisBefore.NewProblems is not null && report.Plan is not null && report.Plan.Included is not null &&
        report.Plan.Excluded is not null && report.Protection is not null && report.TweakResults is not null &&
        report.Repairs is not null && report.Repairs.Results is not null && report.DiagnosisAfter is not null &&
        report.DiagnosisAfter.Problems is not null && report.DiagnosisAfter.KeyMetrics is not null &&
        report.DiagnosisAfter.ResolvedProblems is not null && report.DiagnosisAfter.ContinuingProblems is not null &&
        report.DiagnosisAfter.NewProblems is not null && report.Measurement is not null &&
        report.ErrorsAndWarnings is not null && report.ErrorsAndWarnings.Errors is not null &&
        report.ErrorsAndWarnings.Warnings is not null && report.ErrorsAndWarnings.StageDurations is not null &&
        report.TesterOpinion is not null && report.Consent is not null && report.Consent.DataSent is not null;

    private static void RemoveFile(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }

    private sealed record QueueEnvelope(int SchemaVersion, DateTimeOffset QueuedAt, RunReport Report,
        int Attempts = 0, DateTimeOffset? NextAttemptAt = null);
}
