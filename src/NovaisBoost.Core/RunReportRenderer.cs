using System.Globalization;
using System.Net;
using System.Text;

namespace NovaisBoost.Core;

/// <summary>Renders the same twelve-section run report as Markdown or a self-contained HTML document.</summary>
public static class RunReportRenderer
{
    private sealed record ReportSection(string Title, IReadOnlyList<ReportRow> Rows);
    private sealed record ReportRow(string Label, string Value);

    public static string Markdown(RunReport report, string? language = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        var actualLanguage = language ?? Strings.Language;
        var builder = new StringBuilder();
        builder.Append("# ").Append(EscapeMarkdown(L(actualLanguage, "runReport.title"))).AppendLine();
        foreach (var section in Sections(report, actualLanguage))
        {
            builder.AppendLine().Append("## ").Append(EscapeMarkdown(section.Title)).AppendLine();
            if (section.Rows.Count == 0)
            {
                builder.Append("- ").AppendLine(EscapeMarkdown(L(actualLanguage, "diagnosticHtml.none")));
                continue;
            }

            foreach (var row in section.Rows)
                builder.Append("- **").Append(EscapeMarkdown(row.Label)).Append("**: ")
                    .AppendLine(EscapeMarkdown(row.Value));
        }
        return builder.ToString();
    }

    public static string Html(RunReport report, string? language = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        var actualLanguage = language ?? Strings.Language;
        var body = new StringBuilder();
        foreach (var section in Sections(report, actualLanguage))
        {
            body.Append("<section class=\"card\"><h2>").Append(EscapeHtml(section.Title)).AppendLine("</h2>");
            if (section.Rows.Count == 0)
            {
                body.Append("<p>").Append(EscapeHtml(L(actualLanguage, "diagnosticHtml.none"))).AppendLine("</p>");
            }
            else
            {
                body.AppendLine("<ul>");
                foreach (var row in section.Rows)
                    body.Append("<li><strong>").Append(EscapeHtml(row.Label)).Append(":</strong> ")
                        .Append(EscapeHtml(row.Value)).AppendLine("</li>");
                body.AppendLine("</ul>");
            }
            body.AppendLine("</section>");
        }

        return DiagnosticHtml.Document(L(actualLanguage, "runReport.title"), report.Identification.AppVersion,
            report.Identification.StartedAt, body.ToString(), actualLanguage);
    }

    private static List<ReportSection> Sections(RunReport report, string language)
    {
        var culture = CultureInfo.GetCultureInfo(language);
        var id = report.Identification;
        var hw = report.HardwareAndSystem;
        var before = report.DiagnosisBefore;
        var after = report.DiagnosisAfter;
        var hardwareRows = new List<ReportRow> { Row(language, "cpu", Text(hw.Cpu, language)) };
        hardwareRows.AddRange(hw.Gpus.Select(gpu => new ReportRow(L(language, "runReport.field.gpu"),
            gpu.DriverVersion is null ? gpu.Model : $"{gpu.Model} ({L(language, "runReport.field.driver")}: {gpu.DriverVersion})")));
        hardwareRows.AddRange(
        [
            Row(language, "ram", hw.RamGigabytes is { } ram ? $"{Number(ram, culture)} GB" : L(language, "runReport.value.notAvailable")),
            Row(language, "memorySpeed", hw.RamMegatransfersPerSecond is { } speed ? $"{Number(speed, culture)} MT/s" : L(language, "runReport.value.notAvailable")),
            Row(language, "memoryChannels", Number(hw.MemoryChannels, culture)),
            Row(language, "memoryProfile", Text(hw.MemoryProfile, language)),
            Row(language, "storage", List(hw.StorageDevices, language)),
            Row(language, "displays", List(hw.Displays.Select(display =>
                $"{Text(display.Name, language)} ({L(language, "runReport.field.currentRefreshRate")}: {Number(display.CurrentRefreshRate, culture)} Hz; " +
                $"{L(language, "runReport.field.maximumRefreshRate")}: {Number(display.MaximumRefreshRate, culture)} Hz)"), language)),
            Row(language, "formFactor", hw.FormFactor is { } form ? L(language, $"formFactor.{form.ToString().ToLowerInvariant()}") : L(language, "runReport.value.notAvailable")),
            Row(language, "onBattery", Bool(hw.OnBattery, language)),
            Row(language, "windowsVersion", Text(hw.WindowsVersion, language)),
            Row(language, "windowsBuild", Text(hw.WindowsBuild, language)),
            Row(language, "windowsEdition", Text(hw.WindowsEdition, language)),
            Row(language, "architecture", Text(hw.Architecture, language)),
            Row(language, "antiCheats", List(hw.AntiCheatsDetected, language))
        ]);
        var sections = new List<ReportSection>(12)
        {
            Section(language, "identification",
                Row(language, "pcName", Text(id.PcName, language)),
                Row(language, "installationId", id.InstallationId is { } installationId
                    ? installationId.ToString("D", CultureInfo.InvariantCulture) : L(language, "runReport.value.notAvailable")),
                Row(language, "appVersion", id.AppVersion),
                Row(language, "startedAt", DiagnosticHtml.FormatLocalizedDate(id.StartedAt, culture)),
                Row(language, "duration", id.Duration.ToString("c", CultureInfo.InvariantCulture)),
                Row(language, "mode", L(language, id.Mode == RunReportMode.Apply ? "runReport.value.apply" : "runReport.value.simulation")),
                Row(language, "selectedLevel", id.SelectedLevel is { } level ? Level(level, language) : L(language, "runReport.value.notAvailable")),
                Row(language, "game", Text(id.Game, language)),
                Row(language, "profile", Text(id.Profile, language))),
            new ReportSection(L(language, "runReport.section.hardwareAndSystem"), hardwareRows),
            DiagnosisSection(language, "diagnosisBefore", before, culture, includeCurrent: true),
            PlanSection(language, report.Plan),
            Section(language, "protection",
                Row(language, "restorePointCreated", Bool(report.Protection.RestorePointCreated, language)),
                Row(language, "restorePointSkipReason", Text(report.Protection.RestorePointSkipReason, language)),
                Row(language, "backupId", Text(report.Protection.BackupId, language)),
                Row(language, "savedValueCount", Number(report.Protection.SavedValueCount, culture))),
            TweakResultsSection(language, report.TweakResults),
            RepairsSection(language, report.Repairs),
            DiagnosisAfterSection(language, after, culture),
            MeasurementSection(language, report.Measurement, culture),
            ErrorsSection(language, report.ErrorsAndWarnings),
            Section(language, "testerOpinion",
                Row(language, "rating", report.TesterOpinion.Rating is { } rating
                    ? Number(rating, culture) : L(language, "runReport.value.notAvailable")),
                Row(language, "comment", Text(report.TesterOpinion.Comment, language))),
            Section(language, "consent",
                Row(language, "userConsentGiven", Bool(report.Consent.UserConsentGiven, language)),
                Row(language, "dataSent", List(report.Consent.DataSent, language)),
                Row(language, "sentAt", report.Consent.SentAt is { } sentAt
                    ? DiagnosticHtml.FormatLocalizedDate(sentAt, culture) : L(language, "runReport.value.notAvailable")),
                Row(language, "payloadSha256", Text(report.Consent.PayloadSha256, language)))
        };
        return sections;
    }

    private static ReportSection DiagnosisSection(string language, string key, RunReportDiagnosis diagnosis,
        CultureInfo culture, bool includeCurrent)
    {
        var rows = new List<ReportRow>
        {
            Row(language, "healthScore", diagnosis.HealthScore is { } score
                ? $"{Number(score, culture)}/100" : L(language, "runReport.value.notAvailable"))
        };
        if (includeCurrent)
            AddProblems(rows, language, "problem", diagnosis.Problems, culture);
        AddMetrics(rows, language, diagnosis.KeyMetrics, culture);
        return new ReportSection(L(language, $"runReport.section.{key}"), rows);
    }

    private static ReportSection DiagnosisAfterSection(string language, RunReportDiagnosis diagnosis, CultureInfo culture)
    {
        var rows = new List<ReportRow>
        {
            Row(language, "healthScore", diagnosis.HealthScore is { } score
                ? $"{Number(score, culture)}/100" : L(language, "runReport.value.notAvailable"))
        };
        AddProblems(rows, language, "resolved", diagnosis.ResolvedProblems, culture);
        AddProblems(rows, language, "continuing", diagnosis.ContinuingProblems, culture);
        AddProblems(rows, language, "new", diagnosis.NewProblems, culture);
        AddMetrics(rows, language, diagnosis.KeyMetrics, culture);
        return new ReportSection(L(language, "runReport.section.diagnosisAfter"), rows);
    }

    private static void AddProblems(List<ReportRow> rows, string language, string label, IReadOnlyList<RunReportProblem> problems,
        CultureInfo culture)
    {
        if (problems.Count == 0)
        {
            rows.Add(new ReportRow(L(language, $"runReport.field.{label}"), L(language, "diagnosticHtml.none")));
            return;
        }

        foreach (var problem in problems)
        {
            var value = $"{problem.Id} · {problem.Title}: {problem.Detail} → {problem.Action}";
            if (problem.EstimatedCost is { } cost)
                value += $" · {L(language, "runReport.field.cost")}: {Number(cost, culture)}";
            rows.Add(new ReportRow(L(language, $"runReport.value.severity.{problem.Severity.ToString().ToLowerInvariant()}"), value));
        }
    }

    private static void AddMetrics(List<ReportRow> rows, string language, IReadOnlyList<RunReportMetric> metrics, CultureInfo culture)
    {
        foreach (var metric in metrics)
        {
            var value = Number(metric.Value, culture);
            if (!string.IsNullOrWhiteSpace(metric.Unit))
                value += $" {metric.Unit}";
            if (!string.IsNullOrWhiteSpace(metric.Status))
                value += $" · {metric.Status}";
            rows.Add(new ReportRow(metric.Name, value));
        }
    }

    private static ReportSection PlanSection(string language, RunReportPlan plan)
    {
        var rows = new List<ReportRow>();
        AddTweaks(rows, language, "included", plan.Included, excluded: false);
        AddTweaks(rows, language, "excluded", plan.Excluded, excluded: true);
        return new ReportSection(L(language, "runReport.section.plan"), rows);
    }

    private static void AddTweaks(List<ReportRow> rows, string language, string label,
        IReadOnlyList<RunReportPlannedTweak> tweaks, bool excluded)
    {
        if (tweaks.Count == 0)
        {
            rows.Add(new ReportRow(L(language, $"runReport.field.{label}"), L(language, "diagnosticHtml.none")));
            return;
        }

        foreach (var tweak in tweaks)
        {
            var value = $"{tweak.Id} · {tweak.Name}";
            if (excluded && tweak.ExclusionReason is { } reason)
                value += $" · {L(language, "runReport.field.exclusionReason")}: {OutcomeReason(reason, language)}";
            if (excluded && !string.IsNullOrWhiteSpace(tweak.ReasonDetail))
                value += $" ({tweak.ReasonDetail})";
            rows.Add(new ReportRow(L(language, $"runReport.field.{label}"), value));
        }
    }

    private static ReportSection TweakResultsSection(string language, IReadOnlyList<RunReportTweakResult> results)
    {
        var rows = new List<ReportRow>();
        foreach (var result in results)
        {
            var outcome = result.Outcome;
            rows.Add(new ReportRow(L(language, "runReport.field.status"),
                $"{outcome.TweakId} · {result.Name}: {OutcomeStatus(outcome.Status, language)}"));
            if (outcome.Reason is { } reason)
                rows.Add(new ReportRow(L(language, "runReport.field.exclusionReason"), OutcomeReason(reason, language)));
            foreach (var value in outcome.Values ?? [])
            {
                var after = value.ValueAfter ?? L(language, "runReport.value.notAvailable");
                var verification = value.Verified is { } verified
                    ? L(language, verified ? "runReport.value.verified" : "runReport.value.unverified")
                    : L(language, "runReport.value.notAvailable");
                rows.Add(new ReportRow(value.Target,
                    $"{L(language, "runReport.field.valueBefore")}: {value.ValueBefore} · " +
                    $"{L(language, "runReport.field.valueExpected")}: {value.ValueExpected} · " +
                    $"{L(language, "runReport.field.valueAfter")}: {after} · " +
                    $"{L(language, "runReport.field.verified")}: {verification}"));
                if (value.Error is not null)
                    rows.Add(new ReportRow(L(language, "runReport.field.error"), value.Error));
            }
            if (outcome.Error is not null)
                rows.Add(new ReportRow(L(language, "runReport.field.error"), outcome.Error));
            rows.Add(new ReportRow(L(language, "runReport.field.requiresRestart"), Bool(result.RequiresRestart, language)));
        }
        if (results.Count == 0)
            rows.Add(new ReportRow(L(language, "runReport.field.status"), L(language, "diagnosticHtml.none")));
        return new ReportSection(L(language, "runReport.section.tweakResults"), rows);
    }

    private static ReportSection RepairsSection(string language, RunReportRepairs repairs)
    {
        var rows = repairs.Results.Select(repair => new ReportRow(L(language, "runReport.field.repairResult"),
            $"{repair.Id} · {repair.Name}: {repair.Status}" +
            (repair.Error is null ? "" : $" · {L(language, "runReport.field.error")}: {repair.Error}"))).ToList();
        if (rows.Count == 0)
            rows.Add(new ReportRow(L(language, "runReport.field.repairResult"), L(language, "diagnosticHtml.none")));
        return new ReportSection(L(language, "runReport.section.repairs"), rows);
    }

    private static ReportSection MeasurementSection(string language, RunReportMeasurement measurement, CultureInfo culture)
    {
        var rows = new List<ReportRow>();
        if (measurement.AbTest is not { } test)
        {
            rows.Add(Row(language, "notMeasuredReason", Text(measurement.NotMeasuredReason, language,
                L(language, "runReport.value.notMeasured"))));
            return new ReportSection(L(language, "runReport.section.measurement"), rows);
        }

        rows.Add(Row(language, "game", test.Game));
        rows.Add(Row(language, "rounds", Number(test.Rounds, culture)));
        rows.Add(Row(language, "averageFpsBefore", Number(test.AverageFpsBefore, culture)));
        rows.Add(Row(language, "averageFpsAfter", Number(test.AverageFpsAfter, culture)));
        rows.Add(Row(language, "onePercentLowBefore", Number(test.OnePercentLowFpsBefore, culture)));
        rows.Add(Row(language, "onePercentLowAfter", Number(test.OnePercentLowFpsAfter, culture)));
        rows.Add(Row(language, "latencyBefore", Milliseconds(test.LatencyMsBefore, culture)));
        rows.Add(Row(language, "latencyAfter", Milliseconds(test.LatencyMsAfter, culture)));
        rows.Add(Row(language, "gainIndex", Number(test.GainIndex, culture)));
        rows.Add(Row(language, "confidenceInterval", test.GainIndexConfidenceInterval is { } interval
            ? $"{Number(interval.LowerBound, culture)}–{Number(interval.UpperBound, culture)} ({Number(interval.ConfidencePercent, culture)}%)"
            : L(language, "runReport.value.notAvailable")));
        rows.Add(Row(language, "coefficientVariation", test.CoefficientOfVariationPercent is { } cv
            ? $"{Number(cv, culture)}%" : L(language, "runReport.value.notAvailable")));
        return new ReportSection(L(language, "runReport.section.measurement"), rows);
    }

    private static ReportSection ErrorsSection(string language, RunReportErrorsAndWarnings notes)
    {
        var rows = new List<ReportRow>();
        rows.AddRange(notes.Errors.Select(error => new ReportRow(L(language, "runReport.field.error"),
            $"{error.Stage}: {error.Message}" + (error.Type is null ? "" : $" ({error.Type})"))));
        rows.AddRange(notes.Warnings.Select(warning => new ReportRow(L(language, "runReport.field.warning"), warning)));
        rows.AddRange(notes.StageDurations.Select(stage => new ReportRow(L(language, "runReport.field.stageDuration"),
            $"{stage.Stage}: {stage.Duration.ToString("c", CultureInfo.InvariantCulture)}")));
        if (rows.Count == 0)
            rows.Add(new ReportRow(L(language, "runReport.field.warning"), L(language, "diagnosticHtml.none")));
        return new ReportSection(L(language, "runReport.section.errorsAndWarnings"), rows);
    }

    private static ReportSection Section(string language, string key, params ReportRow[] rows) =>
        new(L(language, $"runReport.section.{key}"), rows);

    private static ReportRow Row(string language, string key, string value) =>
        new(L(language, $"runReport.field.{key}"), value);

    private static string OutcomeStatus(TweakOutcomeStatus status, string language) =>
        L(language, $"tweakOutcome.status.{char.ToLowerInvariant(status.ToString()[0])}{status.ToString()[1..]}");

    private static string OutcomeReason(TweakOutcomeReason reason, string language) =>
        L(language, $"tweakOutcome.reason.{char.ToLowerInvariant(reason.ToString()[0])}{reason.ToString()[1..]}");

    private static string Level(TweakLevel level, string language) =>
        L(language, $"runReport.value.level.{level.ToString().ToLowerInvariant()}");

    private static string Bool(bool? value, string language) => L(language, value switch
    {
        true => "runReport.value.yes",
        false => "runReport.value.no",
        null => "runReport.value.notAvailable"
    });

    private static string Text(string? value, string language, string? fallback = null) =>
        string.IsNullOrWhiteSpace(value) ? fallback ?? L(language, "runReport.value.notAvailable") : value;

    private static string List(IEnumerable<string> values, string language) =>
        values.Any() ? string.Join(", ", values) : L(language, "diagnosticHtml.none");

    private static string Number(double? value, CultureInfo culture) =>
        value?.ToString("0.##", culture) ?? L(Strings.Detect(culture), "runReport.value.notAvailable");

    private static string Milliseconds(double? value, CultureInfo culture) =>
        value is { } milliseconds ? $"{Number(milliseconds, culture)} ms" : L(Strings.Detect(culture), "runReport.value.notAvailable");

    private static string L(string language, string key) => Strings.In(language, key);

    private static string EscapeMarkdown(string value) => value.Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal)
        .Replace("\r\n", "<br>", StringComparison.Ordinal).Replace("\r", "<br>", StringComparison.Ordinal)
        .Replace("\n", "<br>", StringComparison.Ordinal).Replace("`", "\\`", StringComparison.Ordinal)
        .Replace("*", "\\*", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal)
        .Replace("#", "\\#", StringComparison.Ordinal).Replace("|", "\\|", StringComparison.Ordinal);

    private static string EscapeHtml(string value) => WebUtility.HtmlEncode(value);
}
