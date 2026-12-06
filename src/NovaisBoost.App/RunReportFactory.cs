using System.Diagnostics;
using System.Globalization;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App;

internal static class RunReportFactory
{
    private static readonly HashSet<string> KeyMetricIds = ["FR-01", "FR-02", "LT-01", "LT-10", "NW-01", "RM-02"];

    public static RunReport Create(AppServices app, DateTimeOffset startedAt, TimeSpan duration, RunReportMode mode,
        string? game = null, TweakLevel? level = null, DiagnosticReport? before = null, DiagnosticReport? after = null,
        SimulationScan? scan = null, IReadOnlyList<BatchResult>? results = null,
        IReadOnlyList<TweakDefinition>? userDeselected = null, RunReportPlan? planOverride = null,
        IReadOnlyList<RunReportTweakResult>? tweakResultsOverride = null,
        IReadOnlyList<RunReportRepairResult>? repairs = null, RunReportAbMeasurement? measurement = null,
        string? notMeasuredReason = null, IReadOnlyList<string>? warnings = null, bool includeBatchAsRepairs = false)
    {
        results ??= [];
        var pc = app.Pc;
        var excluded = (scan?.Excluded ?? []).Concat((userDeselected ?? []).Select(tweak =>
            new TweakPlanExclusion(tweak, new TweakOutcome(tweak.Id, TweakOutcomeStatus.Skipped,
                TweakOutcomeReason.UserDeselected)))).ToArray();
        var deselectedIds = (userDeselected ?? []).Select(tweak => tweak.Id).ToHashSet(StringComparer.Ordinal);
        var included = scan is null
            ? results.Select(result => result.Tweak).Where(tweak => !deselectedIds.Contains(tweak.Id)).ToArray()
            : scan.Pending.Select(item => item.Tweak).Where(tweak => !deselectedIds.Contains(tweak.Id))
                .DistinctBy(tweak => tweak.Id, StringComparer.Ordinal).ToArray();
        var outcomeResults = scan is null ? [] : scan.Excluded.Select(item =>
                new RunReportTweakResult(item.Tweak.DisplayName, item.Outcome, item.Tweak.RequiresReboot))
            .Concat(scan.AlreadySet.Select(outcome =>
            {
                var tweak = app.AllTweaks.FirstOrDefault(item => item.Id == outcome.TweakId);
                return new RunReportTweakResult(tweak?.DisplayName ?? outcome.TweakId, outcome, tweak?.RequiresReboot == true);
            })).Concat((userDeselected ?? []).Select(tweak => new RunReportTweakResult(tweak.DisplayName,
                new TweakOutcome(tweak.Id, TweakOutcomeStatus.Skipped, TweakOutcomeReason.UserDeselected), tweak.RequiresReboot))).ToArray();
        var appliedResults = results.Select(result => new RunReportTweakResult(result.Tweak.DisplayName,
            result.Outcome ?? new TweakOutcome(result.Tweak.Id,
                result.Error is null ? TweakOutcomeStatus.AppliedUnverified : TweakOutcomeStatus.Failed,
                Error: result.Error), result.Tweak.RequiresReboot));
        var simulationResults = mode == RunReportMode.Simulation
            ? (scan?.Pending ?? []).Where(item => !deselectedIds.Contains(item.Tweak.Id)).Select(item =>
                new RunReportTweakResult(item.Tweak.DisplayName, new TweakOutcome(item.Tweak.Id,
                    TweakOutcomeStatus.Skipped, Error: Strings.T("runReport.value.simulationSkipped")), item.Tweak.RequiresReboot))
            : [];
        var allResults = (tweakResultsOverride ?? outcomeResults).Concat(simulationResults).Concat(appliedResults).ToArray();
        var plan = planOverride ?? new RunReportPlan(
            included.Select(tweak => new RunReportPlannedTweak(tweak.Id, tweak.DisplayName)).ToArray(),
            excluded.Select(item => new RunReportPlannedTweak(item.Tweak.Id, item.Tweak.DisplayName,
                    item.Outcome.Reason, item.Outcome.Error))
                .Concat((scan?.AlreadySet ?? []).Select(outcome =>
                {
                    var tweak = app.AllTweaks.FirstOrDefault(item => item.Id == outcome.TweakId);
                    return new RunReportPlannedTweak(outcome.TweakId, tweak?.DisplayName ?? outcome.TweakId,
                        null, TweakOutcomeText.Status(TweakOutcomeStatus.AlreadySet));
                })).ToArray());
        var noteWarnings = (warnings ?? []).ToList();
        if (mode == RunReportMode.Simulation && included.Length > 0)
            noteWarnings.Add(Strings.T("runReport.warning.simulation"));

        var applied = results.Any(result => result.Error is null && result.Changes.Count > 0);
        SnapshotInfo? backup = null;
        if (mode == RunReportMode.Apply)
        {
            try { backup = app.Snapshots.GetActive(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                noteWarnings.Add(Strings.T("runReport.warning.backupReadFailed", error.Message));
            }
        }

        var beforeProblems = before?.Findings ?? [];
        var afterProblems = after?.Findings ?? [];
        var beforeIds = beforeProblems.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var afterIds = afterProblems.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var reportRepairsById = (repairs ?? []).ToDictionary(item => item.Id, StringComparer.Ordinal);
        if (includeBatchAsRepairs)
            foreach (var result in results)
                reportRepairsById[result.Tweak.Id] = new RunReportRepairResult(result.Tweak.Id, result.Tweak.DisplayName,
                    result.Outcome is { } outcome ? TweakOutcomeText.Status(outcome.Status) :
                        result.Error is null ? Strings.T("runReport.value.detected") : Strings.T("tweakOutcome.status.failed"),
                    result.Error);
        var reportRepairs = reportRepairsById.Values.ToArray();
        bool? restorePointCreated = mode == RunReportMode.Simulation ? null : backup is null ? null : backup.RestorePointNumber > 0;
        var restorePointSkipReason = mode == RunReportMode.Simulation
            ? Strings.T("runReport.protection.simulation")
            : restorePointCreated == true ? null
            : results.FirstOrDefault(result => result.Error is not null)?.Error ?? Strings.T("runReport.protection.noChange");

        return new RunReport
        {
            Identification = new RunReportIdentification(null, null, Program.Version, startedAt, duration, mode,
                level, game, app.Profiles.Count == 0 ? null : string.Join(", ", app.Profiles.Select(profile => profile.Id).Distinct(StringComparer.Ordinal))),
            HardwareAndSystem = Hardware(app, pc),
            DiagnosisBefore = Diagnosis(before, app, pc, [], [], []),
            Plan = plan,
            Protection = new RunReportProtection(restorePointCreated,
                restorePointSkipReason, backup is null ? null : backup.RestorePointNumber.ToString(CultureInfo.InvariantCulture),
                applied ? results.Sum(result => result.Changes.Count) : null),
            TweakResults = allResults,
            Repairs = new RunReportRepairs(reportRepairs),
            DiagnosisAfter = Diagnosis(after, app, pc,
                beforeProblems.Where(problem => !afterIds.Contains(problem.Id)).ToArray(),
                beforeProblems.Where(problem => afterIds.Contains(problem.Id)).ToArray(),
                afterProblems.Where(problem => !beforeIds.Contains(problem.Id)).ToArray()),
            Measurement = new RunReportMeasurement(notMeasuredReason ?? (measurement is null ? Strings.T("runReport.value.notMeasured") : null), measurement),
            ErrorsAndWarnings = new RunReportErrorsAndWarnings(
                results.Where(result => result.Error is not null).Select(result => new RunReportError(
                    Strings.T("runReport.stage.apply"), result.Error!)).ToArray(),
                noteWarnings,
                [new RunReportStageDuration(Strings.T("runReport.stage.run"), duration)]),
            TesterOpinion = new RunReportTesterOpinion(null, null),
            Consent = new RunReportConsent(null, [], null, null)
        };
    }

    public static RunReportPlan PlanForResults(IEnumerable<RunReportTweakResult> results) =>
        new(results.Select(result => new RunReportPlannedTweak(result.Outcome.TweakId, result.Name)).ToArray(), []);

    public static IReadOnlyList<RunReportRepairResult> RepairScanResults(RepairScan scan) =>
        scan.Found.Select(item => new RunReportRepairResult(item.Repair.Id, item.Repair.DisplayName,
                Strings.T("runReport.value.detected")))
            .Concat(scan.Unreadable.Select(item => new RunReportRepairResult(item.Repair.Id, item.Repair.DisplayName,
                Strings.T("tweakOutcome.status.skipped"), item.Reason))).ToArray();

    private static RunReportHardwareSystem Hardware(AppServices app, HardwareSnapshot pc)
    {
        var modules = pc.Memory?.Modules ?? [];
        var slots = DataCatalog.MemorySlots();
        var channels = modules.Select(module => KnownSoftware.ChannelOf(module, pc.Board?.Manufacturer, slots)).ToArray();
        int? channelCount = channels.Length > 0 && channels.All(channel => channel is not null)
            ? channels.Distinct().Count() : null;
        return new RunReportHardwareSystem(pc.Cpu?.Name,
            pc.Gpus.Select(gpu => new RunReportGpu(gpu.Name, gpu.DriverVersion)).ToArray(),
            pc.Memory is { TotalBytes: > 0 } memory ? memory.TotalBytes / 1_073_741_824d : null,
            modules.Where(module => module.ConfiguredMts > 0).Select(module => module.ConfiguredMts).DefaultIfEmpty().Max() is var mts and > 0 ? mts : null,
            channelCount,
            null,
            pc.Disks.Select(disk => $"{disk.Name} · {disk.Media}").ToArray(),
            pc.Displays.Select(display => new RunReportDisplay(display.Name, display.CurrentHz, display.MaxHz)).ToArray(),
            pc.Os.FormFactor,
            pc.Os.OnBattery,
            pc.Os.DisplayVersion,
            pc.Os.Build,
            pc.Os.Caption,
            System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString(),
            app.Games.Select(item => item.Game.AntiCheat)
                .Where(value => !string.IsNullOrWhiteSpace(value) && !value.Equals("VAC", StringComparison.OrdinalIgnoreCase) &&
                    !value.Equals("nenhum", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private static RunReportDiagnosis Diagnosis(DiagnosticReport? report, AppServices app, HardwareSnapshot pc,
        IReadOnlyList<Finding> resolved, IReadOnlyList<Finding> continuing, IReadOnlyList<Finding> newProblems)
    {
        var samples = app.Measurements.Report(includeStatistics: false).Select(item => item.Latest).OfType<MetricSample>()
            .Where(sample => KeyMetricIds.Contains(sample.MetricId) && (sample.Value.HasValue || sample.Text is not null));
        var metrics = Core.Telemetry.TelemetryReport.Rows(samples)
            .Select(row => new RunReportMetric(row.Id, row.Name, row.Value, row.Unit, row.Text)).ToList();
        if (pc.Memory is { UsageKnown: true } memory && metrics.All(metric => metric.Id != "RM-02"))
            metrics.Add(new RunReportMetric("RM-02", Strings.T("runReport.metric.ramFree"),
                memory.AvailableBytes / 1_073_741_824d, "GB"));
        if (pc.TopProcesses.Count > 0)
            metrics.Add(new RunReportMetric("PROC-01", Strings.T("runReport.metric.topProcessEntries"), pc.TopProcesses.Count, "processes"));

        static RunReportProblem Map(Finding finding) => new(finding.Id, finding.Title, finding.Detail, finding.Recommendation,
            finding.Severity, finding.Penalty);
        return new RunReportDiagnosis(report?.Score, report?.Findings.Select(Map).ToArray() ?? [], metrics,
            resolved.Select(Map).ToArray(), continuing.Select(Map).ToArray(), newProblems.Select(Map).ToArray());
    }
}
