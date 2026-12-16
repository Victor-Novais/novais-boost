using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NovaisBoost.Server.Api.Webhooks;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Data;

public sealed partial class AlertEvaluator(
    NovaisBoostDbContext database,
    TimeProvider clock,
    IWebhookNotifier webhookNotifier,
    ILogger<AlertEvaluator> logger)
{
    private static readonly string[] ExecutionStatuses = ["appliedVerified", "appliedUnverified", "alreadySet", "failed", "reverted"];
    private static readonly string[] AppliedStatuses = ["appliedVerified", "appliedUnverified"];
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task EvaluateOnceAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow();
        var findings = await EvaluateRulesAsync(now, cancellationToken);
        var desired = findings.ToDictionary(finding => (finding.Kind, finding.Key));
        var active = await database.Alerts.Where(alert => alert.ResolvedAt == null).ToArrayAsync(cancellationToken);
        var activeByKey = active.ToDictionary(alert => (alert.Kind, alert.Key));
        var newlyOpened = new List<AlertRecord>();

        foreach (var finding in findings)
        {
            var details = JsonSerializer.Serialize(new { evidence = finding.Evidence, suggestedAction = finding.SuggestedAction }, JsonOptions);
            if (activeByKey.TryGetValue((finding.Kind, finding.Key), out var alert))
            {
                alert.Severity = finding.Severity;
                alert.LastSeenAt = now;
                alert.Details = details;
                continue;
            }

            alert = new AlertRecord
            {
                Id = Guid.NewGuid(),
                Kind = finding.Kind,
                Key = finding.Key,
                Severity = finding.Severity,
                OpenedAt = now,
                LastSeenAt = now,
                Details = details
            };
            database.Alerts.Add(alert);
            newlyOpened.Add(alert);
        }

        foreach (var alert in active)
        {
            if (!desired.ContainsKey((alert.Kind, alert.Key)))
            {
                alert.ResolvedAt = now;
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        if (newlyOpened.Count == 0)
        {
            return;
        }

        var setting = await database.Settings.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Key == WebhookSettings.EncryptedUrlSettingKey, cancellationToken);
        var protectedUrl = setting is null ? null : DeserializeProtectedUrl(setting.Value);
        if (protectedUrl is null)
        {
            return;
        }

        foreach (var alert in newlyOpened)
        {
            try
            {
                await webhookNotifier.NotifyAsync(alert, protectedUrl, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                LogWebhookDeliveryFailed(logger, exception.GetType().Name);
            }
        }
    }

    private async Task<List<AlertFinding>> EvaluateRulesAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var findings = new List<AlertFinding>();
        var sevenDaysAgo = now - TimeSpan.FromDays(7);
        var eightDaysAgo = now - TimeSpan.FromDays(8);

        var recentFailures = await (
            from tweak in database.RunTweaks.AsNoTracking()
            join run in database.Runs.AsNoTracking() on tweak.RunId equals run.Id
            where tweak.Status == "failed" && run.StartedAt >= sevenDaysAgo && run.StartedAt <= now
            group run by tweak.TweakId into rows
            select new TweakFailureEvidence(rows.Key, rows.Count(), rows.Select(run => run.InstallationId).Distinct().Count())
        ).ToArrayAsync(cancellationToken);
        foreach (var failure in recentFailures.Where(row => row.Installations >= 2))
        {
            findings.Add(Finding("tweak_failure_multi_pc", failure.TweakId, "high",
                new { tweakId = failure.TweakId, failedRuns = failure.Failures, installations = failure.Installations },
                "Reproduzir o ajuste no laboratório e abrir um BUG se a falha for confirmada."));
        }

        var unverifiedStats = await database.RunTweaks.AsNoTracking()
            .Where(tweak => ExecutionStatuses.Contains(tweak.Status))
            .GroupBy(tweak => tweak.TweakId)
            .Select(group => new TweakExecutionEvidence(group.Key, group.Count(), group.Count(tweak => tweak.Status == "appliedUnverified")))
            .ToArrayAsync(cancellationToken);
        foreach (var stats in unverifiedStats.Where(row => row.Executions >= 10 && row.Unverified * 100d / row.Executions >= 30d))
        {
            findings.Add(Finding("tweak_unverified", stats.TweakId, "medium",
                new { tweakId = stats.TweakId, executions = stats.Executions, appliedUnverified = stats.Unverified, percentage = Percentage(stats.Unverified, stats.Executions) },
                "Conferir a reversão e coletar evidência de leitura do valor."));
        }

        var versionStats = await (
            from tweak in database.RunTweaks.AsNoTracking()
            join run in database.Runs.AsNoTracking() on tweak.RunId equals run.Id
            where ExecutionStatuses.Contains(tweak.Status)
            group tweak by new { tweak.TweakId, run.AppVersion } into rows
            select new TweakVersionEvidence(rows.Key.TweakId, rows.Key.AppVersion, rows.Count(), rows.Count(tweak => tweak.Status == "failed"))
        ).ToArrayAsync(cancellationToken);
        foreach (var regression in FindVersionRegressions(versionStats))
        {
            findings.Add(Finding("version_regression", $"{regression.TweakId}@{regression.CurrentVersion}", "high",
                new
                {
                    tweakId = regression.TweakId,
                    previousVersion = regression.PreviousVersion,
                    previousExecutions = regression.PreviousExecutions,
                    previousFailureRatePercent = Percentage(regression.PreviousFailures, regression.PreviousExecutions),
                    currentVersion = regression.CurrentVersion,
                    currentExecutions = regression.CurrentExecutions,
                    currentFailureRatePercent = Percentage(regression.CurrentFailures, regression.CurrentExecutions),
                    increasePercentagePoints = Percentage(regression.CurrentFailures, regression.CurrentExecutions) - Percentage(regression.PreviousFailures, regression.PreviousExecutions)
                },
                "Comparar a versão atual com a anterior e investigar a mudança."));
        }

        var errorOccurrences = await GetErrorOccurrencesAsync(eightDaysAgo, now, cancellationToken);
        var recentSignatureCandidates = errorOccurrences
            .Where(row => row.ReceivedAt >= now - TimeSpan.FromHours(24))
            .Select(row => row.Signature)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var firstSeen = await GetFirstSeenErrorsAsync(recentSignatureCandidates, cancellationToken);
        var firstSeenBySignature = firstSeen
            .GroupBy(row => row.Signature, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Min(row => row.FirstSeenAt), StringComparer.Ordinal);
        foreach (var entry in firstSeenBySignature.Where(row => row.Value >= now - TimeSpan.FromHours(24) && row.Value <= now))
        {
            findings.Add(Finding("new_error_signature", entry.Key, "medium",
                new { signature = entry.Key, firstSeenAt = entry.Value },
                "Revisar a assinatura redigida e reproduzir o erro."));
        }

        foreach (var group in errorOccurrences.GroupBy(row => row.Signature, StringComparer.Ordinal))
        {
            var currentCount = group.Count(row => row.ReceivedAt >= now - TimeSpan.FromDays(1));
            var previousCount = group.Count(row => row.ReceivedAt >= eightDaysAgo && row.ReceivedAt < now - TimeSpan.FromDays(1));
            var previousDailyAverage = previousCount / 7d;
            if (previousCount > 0 && currentCount > 0 && currentCount >= previousDailyAverage * 3d)
            {
                findings.Add(Finding("error_spike", group.Key, "high",
                    new { signature = group.Key, occurrencesLast24Hours = currentCount, previousSevenDayOccurrences = previousCount, previousDailyAverage },
                    "Revisar a assinatura redigida e reproduzir o erro."));
            }
        }

        var beforeProblems = await (
            from problem in database.RunProblems.AsNoTracking()
            join run in database.Runs.AsNoTracking() on problem.RunId equals run.Id
            where problem.Phase == "before"
            select new RuleRunEvidence(problem.RuleId, problem.RunId, run.OpinionRating)
        ).Distinct().ToArrayAsync(cancellationToken);
        var persistentAfterRuns = await database.RunProblems.AsNoTracking()
            .Where(problem => problem.Phase == "after" && problem.State == "continuing")
            .Select(problem => new RuleRunEvidence(problem.RuleId, problem.RunId, null))
            .Distinct()
            .ToArrayAsync(cancellationToken);
        var persistentAfter = persistentAfterRuns.Select(row => (row.RuleId, row.RunId)).ToHashSet();
        foreach (var group in beforeProblems.GroupBy(row => row.RuleId, StringComparer.Ordinal))
        {
            var triggeredRuns = group.Select(row => row.RunId).Distinct().ToArray();
            var persistentCount = triggeredRuns.Count(runId => persistentAfter.Contains((group.Key, runId)));
            if (triggeredRuns.Length >= 10 && persistentCount * 100d / triggeredRuns.Length >= 80d)
            {
                findings.Add(Finding("rule_persistent", group.Key, "medium",
                    new { ruleId = group.Key, runs = triggeredRuns.Length, continuingAfter = persistentCount, percentage = Percentage(persistentCount, triggeredRuns.Length) },
                    "Revisar o diagnóstico e a evidência das execuções associadas."));
            }
        }

        var appliedActions = await database.RunTweaks.AsNoTracking()
            .Where(tweak => AppliedStatuses.Contains(tweak.Status))
            .Select(tweak => new { tweak.RunId, tweak.TweakId })
            .ToArrayAsync(cancellationToken);
        var appliedActionKeys = appliedActions.Select(row => (row.RunId, row.TweakId)).ToHashSet();
        foreach (var group in beforeProblems.Where(row => row.OpinionRating == 5)
                     .Where(row => !appliedActionKeys.Contains((row.RunId, row.RuleId)))
                     .GroupBy(row => row.RuleId, StringComparer.Ordinal))
        {
            var runCount = group.Select(row => row.RunId).Distinct().Count();
            if (runCount >= 5)
            {
                findings.Add(Finding("rule_suspect", group.Key, "low",
                    new { ruleId = group.Key, fiveStarRunsWithoutAssociatedAction = runCount },
                    "Revisar o diagnóstico e a evidência das execuções associadas."));
            }
        }

        var negativeGainRuns = await database.Runs.AsNoTracking()
            .Where(run => run.GainCiLow != null && run.GainCiHigh != null && run.GainCiLow < 0 && run.GainCiHigh < 0)
            .Select(run => new { run.CpuVendor, run.GpuVendor, run.GainCiLow, run.GainCiHigh })
            .ToArrayAsync(cancellationToken);
        foreach (var group in negativeGainRuns.GroupBy(row => HardwareClass(row.CpuVendor, row.GpuVendor), StringComparer.Ordinal)
                     .Where(group => group.Count() >= 5))
        {
            findings.Add(Finding("gain_negative", group.Key, "high",
                new { hardwareClass = group.Key, abRuns = group.Count(), averageCiLow = group.Average(row => row.GainCiLow), averageCiHigh = group.Average(row => row.GainCiHigh) },
                "Revisar os ensaios A/B antes de alterar qualquer recomendação."));
        }

        var suspectInstallations = await database.Installations
            .Where(installation => installation.Suspect && installation.RevokedAt == null)
            .ToArrayAsync(cancellationToken);
        foreach (var installation in suspectInstallations)
        {
            if (installation.SuspectMarkedAt is { } markedAt && markedAt <= now - TimeSpan.FromDays(7))
            {
                installation.Suspect = false;
                installation.SuspectMarkedAt = null;
                installation.InvalidSchemaCount = 0;
                installation.InvalidSchemaWindowStartedAt = null;
                continue;
            }

            findings.Add(Finding("installation_suspect", installation.Id.ToString("N"), "medium",
                new { installationId = installation.Id, suspect = true, markedAt = installation.SuspectMarkedAt },
                "Revisar os limites e as validações da instalação."));
        }

        var sessions = await database.ServerSessions.AsNoTracking()
            .Select(session => new ServerSessionEvidence(session.StartedAt, session.StoppedAt, session.BackupOk))
            .ToArrayAsync(cancellationToken);
        var latestSuccessfulBackup = sessions.Where(row => row.BackupOk)
            .Select(row => row.StoppedAt ?? row.StartedAt)
            .DefaultIfEmpty()
            .Max();
        var staleSessions = sessions.Where(row => !row.BackupOk)
            .Select(row => row.StoppedAt ?? row.StartedAt)
            .Where(at => at < now - TimeSpan.FromDays(7) && (latestSuccessfulBackup == default || at > latestSuccessfulBackup))
            .Count();
        if (staleSessions > 0)
        {
            findings.Add(Finding("server_backup_stale", "server", "high",
                new { unbackedSessionsOlderThanSevenDays = staleSessions, lastSuccessfulBackupAt = latestSuccessfulBackup == default ? (DateTimeOffset?)null : latestSuccessfulBackup },
                "Executar o backup e conferir o teste de restauração."));
        }

        var diskSetting = await database.Settings.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Key == "disk_usage_percent", cancellationToken);
        if (diskSetting is not null && TryReadPercentage(diskSetting.Value, out var diskUsage) && diskUsage > 85)
        {
            findings.Add(Finding("server_disk", "volume", "high",
                new { usagePercent = diskUsage, thresholdPercent = 85 },
                "Liberar espaço com o procedimento de operação documentado."));
        }

        return findings;
    }

    private async Task<ErrorOccurrence[]> GetErrorOccurrencesAsync(DateTimeOffset since, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var runErrors = await (
            from error in database.RunErrors.AsNoTracking()
            join run in database.Runs.AsNoTracking() on error.RunId equals run.Id
            where run.StartedAt >= since && run.StartedAt <= now
            select new ErrorOccurrence(error.Signature, run.StartedAt)
        ).ToArrayAsync(cancellationToken);
        var standaloneErrors = await database.ErrorReports.AsNoTracking()
            .Where(error => error.ReceivedAt >= since && error.ReceivedAt <= now)
            .Select(error => new ErrorOccurrence(error.StackSignature, error.ReceivedAt))
            .ToArrayAsync(cancellationToken);
        return [.. runErrors, .. standaloneErrors];
    }

    private async Task<ErrorFirstSeen[]> GetFirstSeenErrorsAsync(string[] signatures, CancellationToken cancellationToken)
    {
        if (signatures.Length == 0)
        {
            return [];
        }

        var runErrorFirsts = await (
            from error in database.RunErrors.AsNoTracking()
            join run in database.Runs.AsNoTracking() on error.RunId equals run.Id
            where signatures.Contains(error.Signature)
            group run by error.Signature into rows
            select new ErrorFirstSeen(rows.Key, rows.Min(run => run.StartedAt))
        ).ToArrayAsync(cancellationToken);
        var standaloneErrorFirsts = await database.ErrorReports.AsNoTracking()
            .Where(error => signatures.Contains(error.StackSignature))
            .GroupBy(error => error.StackSignature)
            .Select(group => new ErrorFirstSeen(group.Key, group.Min(error => error.ReceivedAt)))
            .ToArrayAsync(cancellationToken);
        return [.. runErrorFirsts, .. standaloneErrorFirsts];
    }

    private static IEnumerable<VersionRegression> FindVersionRegressions(IReadOnlyList<TweakVersionEvidence> rows)
    {
        foreach (var tweakGroup in rows.GroupBy(row => row.TweakId, StringComparer.Ordinal))
        {
            var ordered = tweakGroup
                .Select(row => (Row: row, Version: ParseVersion(row.Version)))
                .Where(item => item.Version is not null)
                .OrderBy(item => item.Version)
                .ToArray();
            for (var index = 1; index < ordered.Length; index++)
            {
                var previous = ordered[index - 1].Row;
                var current = ordered[index].Row;
                if (previous.Executions < 10 || current.Executions < 10)
                {
                    continue;
                }

                var previousRate = Percentage(previous.Failures, previous.Executions);
                var currentRate = Percentage(current.Failures, current.Executions);
                if (currentRate - previousRate >= 10d)
                {
                    yield return new VersionRegression(tweakGroup.Key, previous.Version, previous.Executions, previous.Failures,
                        current.Version, current.Executions, current.Failures);
                }
            }
        }
    }

    private static Version? ParseVersion(string version)
    {
        var separator = version.IndexOfAny(['-', '+']);
        var stablePart = separator < 0 ? version : version[..separator];
        return Version.TryParse(stablePart, out var parsed) ? parsed : null;
    }

    private static bool TryReadPercentage(string json, out double percentage)
    {
        percentage = 0;
        try
        {
            using var document = JsonDocument.Parse(json);
            var value = document.RootElement.ValueKind switch
            {
                JsonValueKind.Number when document.RootElement.TryGetDouble(out var number) => number.ToString(CultureInfo.InvariantCulture),
                JsonValueKind.String => document.RootElement.GetString(),
                _ => null
            };
            return value is not null && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out percentage)
                && double.IsFinite(percentage) && percentage is >= 0 and <= 100;
        }
        catch (JsonException)
        {
            return double.TryParse(json, NumberStyles.Float, CultureInfo.InvariantCulture, out percentage)
                && double.IsFinite(percentage) && percentage is >= 0 and <= 100;
        }
    }

    private static string? DeserializeProtectedUrl(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<string>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static AlertFinding Finding(string kind, string key, string severity, object evidence, string suggestedAction) =>
        new(kind, key, severity, evidence, suggestedAction);

    private static double Percentage(int numerator, int denominator) => denominator == 0 ? 0 : numerator * 100d / denominator;

    private static string HardwareClass(string? cpuVendor, string? gpuVendor) => $"{cpuVendor ?? "other"}/{gpuVendor ?? "other"}";

    private sealed record AlertFinding(string Kind, string Key, string Severity, object Evidence, string SuggestedAction);
    private sealed record TweakFailureEvidence(string TweakId, int Failures, int Installations);
    private sealed record TweakExecutionEvidence(string TweakId, int Executions, int Unverified);
    private sealed record TweakVersionEvidence(string TweakId, string Version, int Executions, int Failures);
    private sealed record VersionRegression(string TweakId, string PreviousVersion, int PreviousExecutions, int PreviousFailures,
        string CurrentVersion, int CurrentExecutions, int CurrentFailures);
    private sealed record ErrorOccurrence(string Signature, DateTimeOffset ReceivedAt);
    private sealed record ErrorFirstSeen(string Signature, DateTimeOffset FirstSeenAt);
    private sealed record RuleRunEvidence(string RuleId, Guid RunId, int? OpinionRating);
    private sealed record ServerSessionEvidence(DateTimeOffset StartedAt, DateTimeOffset? StoppedAt, bool BackupOk);

    [LoggerMessage(EventId = 6011, Level = LogLevel.Warning, Message = "Alert webhook delivery failed ({ExceptionType}); the alert remains recorded.")]
    private static partial void LogWebhookDeliveryFailed(ILogger logger, string exceptionType);
}
