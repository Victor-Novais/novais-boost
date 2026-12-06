namespace NovaisBoost.Core;

public enum ProblemGainStatus { NotMeasured, Unstable, NoProvenGain, MeasuredGain, MeasuredLoss }

public sealed record ProblemFoundItem(string Id, Severity Severity, string Title, string Detail, string Action,
    int EstimatedImpactPoints, string EstimatedImpactText, ProblemGainStatus GainStatus, string GainText,
    double? MeasuredChangePercent, double? CiLowPercent, double? CiHighPercent, double? CoefficientOfVariationPercent);

public sealed record ProblemsFoundReport(int DiagnosticScore, string Title, string EmptyText, string CommunityTitle,
    IReadOnlyList<ProblemFoundItem> Items, IReadOnlyList<CommunityGainEstimate> CommunityEstimates);

/// <summary>One localized report model shared by terminal, GUI, HTML, and JSON diagnostic views.</summary>
public static class ProblemsFound
{
    public static IReadOnlyDictionary<string, GainIndexResult> LocalMeasurements(LocalEvidence evidence)
    {
        var measurements = new Dictionary<string, GainIndexResult>(StringComparer.Ordinal);
        foreach (var entry in evidence.Entries.GroupBy(item => item.TweakId, StringComparer.Ordinal).Select(group => group.Last()))
        {
            if (entry.GainIndexChangePercent is not { } change || entry.GainIndexCiLowPercent is not { } low ||
                entry.GainIndexCiHighPercent is not { } high || entry.GainIndexCoefficientOfVariationPercent is not { } variation)
                continue;
            var index = 1 + change / 100;
            if (!double.IsFinite(index) || index <= 0 || !double.IsFinite(low) || !double.IsFinite(high) ||
                high < low || !double.IsFinite(variation) || variation < 0)
                continue;
            var verdict = low > 0 ? Verdict.RealGain : high < 0 ? Verdict.Worse : Verdict.WithinNoise;
            measurements[entry.TweakId] = new(index, change, low, high, verdict, [], variation, variation > 3.0 + 1e-9);
        }
        return measurements;
    }

    public static ProblemsFoundReport Build(DiagnosticReport diagnostic,
        IReadOnlyDictionary<string, GainIndexResult>? localMeasurements = null,
        IEnumerable<CommunityGainEstimate>? communityEstimates = null)
    {
        var items = diagnostic.Findings
            .OrderByDescending(finding => finding.Penalty)
            .ThenBy(finding => finding.Id, StringComparer.Ordinal)
            .Select(finding => BuildItem(finding, localMeasurements?.GetValueOrDefault(finding.Id)))
            .ToArray();
        var collective = (communityEstimates ?? []).Where(ValidCollectiveEstimate)
            .OrderByDescending(estimate => estimate.Samples)
            .ThenBy(estimate => estimate.HardwareClass, StringComparer.Ordinal)
            .ThenBy(estimate => estimate.Tweak, StringComparer.Ordinal)
            .ToArray();
        return new(diagnostic.Score, Strings.T("problems.title"), Strings.T("problems.empty"),
            Strings.T("problems.communityTitle"), Array.AsReadOnly(items), Array.AsReadOnly(collective));
    }

    public static string CostLabel(int points) => Strings.T(points switch
    {
        >= 15 => "problems.cost.high",
        >= 7 => "problems.cost.medium",
        _ => "problems.cost.low"
    }, points);

    public static string GainLabel(ProblemFoundItem item) => item.GainText;

    public static string CollectiveLabel(CommunityGainEstimate estimate) => Community.DescribeExpectedGain(estimate);

    public static string ActionLabel(ProblemFoundItem item) => Strings.T("problems.action", item.Action);

    private static ProblemFoundItem BuildItem(Finding finding, GainIndexResult? result)
    {
        var impact = CostLabel(finding.Penalty);
        if (result is null || !ValidMeasurement(result))
            return new(finding.Id, finding.Severity, finding.Title, finding.Detail, finding.Recommendation,
                finding.Penalty, impact, ProblemGainStatus.NotMeasured, Strings.T("problems.notMeasured"), null, null, null, null);

        var unstable = result.IsUnstable || result.CoefficientOfVariationPercent > 3.0 + 1e-9;
        if (unstable)
            return new(finding.Id, finding.Severity, finding.Title, finding.Detail, finding.Recommendation,
                finding.Penalty, impact, ProblemGainStatus.Unstable,
                Strings.T("gain.unstable", result.CoefficientOfVariationPercent), null, null, null,
                result.CoefficientOfVariationPercent);

        if (result.CiLowPercent > 0 && result.ChangePercent > 0)
            return new(finding.Id, finding.Severity, finding.Title, finding.Detail, finding.Recommendation,
                finding.Penalty, impact, ProblemGainStatus.MeasuredGain,
                Strings.T("problems.measuredGain", result.ChangePercent, result.CiLowPercent, result.CiHighPercent),
                result.ChangePercent, result.CiLowPercent, result.CiHighPercent, result.CoefficientOfVariationPercent);

        if (result.CiHighPercent < 0 && result.ChangePercent < 0)
            return new(finding.Id, finding.Severity, finding.Title, finding.Detail, finding.Recommendation,
                finding.Penalty, impact, ProblemGainStatus.MeasuredLoss,
                Strings.T("problems.measuredLoss", result.ChangePercent, result.CiLowPercent, result.CiHighPercent),
                result.ChangePercent, result.CiLowPercent, result.CiHighPercent, result.CoefficientOfVariationPercent);

        return new(finding.Id, finding.Severity, finding.Title, finding.Detail, finding.Recommendation,
            finding.Penalty, impact, ProblemGainStatus.NoProvenGain, Strings.T("problems.noProvenGain"),
            null, null, null, result.CoefficientOfVariationPercent);
    }

    private static bool ValidMeasurement(GainIndexResult result) =>
        double.IsFinite(result.ChangePercent) && double.IsFinite(result.CiLowPercent) &&
        double.IsFinite(result.CiHighPercent) && result.CiHighPercent >= result.CiLowPercent &&
        double.IsFinite(result.CoefficientOfVariationPercent) && result.CoefficientOfVariationPercent >= 0;

    private static bool ValidCollectiveEstimate(CommunityGainEstimate estimate) =>
        estimate.Samples >= Community.MinSamples && !string.IsNullOrWhiteSpace(estimate.HardwareClass) &&
        !string.IsNullOrWhiteSpace(estimate.Tweak) && double.IsFinite(estimate.OnePercentLowChange) &&
        double.IsFinite(estimate.CiLowPercent) && estimate.CiLowPercent > 0 &&
        double.IsFinite(estimate.CiHighPercent) && estimate.CiHighPercent >= estimate.CiLowPercent;
}
