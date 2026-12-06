using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Core;

public enum ExplanationKind { Tweak, Repair, Metric, Guide }

/// <summary>
/// F39.2: everything the app knows about one tweak, repair, metric or guide, for "--explicar": what it does, where it comes from, how
/// sure we are, what it touches and how to undo it. Text fields are already in the language in use.
/// </summary>
/// <param name="Source">Official page behind the claim; null when the catalog has none (the screen says so).</param>
/// <param name="Evidence">"documented", "measured" or "experimental" (tweaks and repairs), or the metric state (native, bridge, declared).</param>
/// <param name="LocalResult">Result of an A/B test on this PC, when there is one.</param>
/// <param name="Touches">Each setting the tweak reads and writes (registry value, service, task, BCD element...).</param>
public sealed record Explanation(string Id, ExplanationKind Kind, string Name, string Description, string? Category, Uri? Source, string Evidence,
    string? LocalResult, string? Risk, bool? RequiresReboot, string? Compatibility, IReadOnlyList<string> Touches, string Reversal,
    string? Unit = null, string? Collector = null, string? Reason = null, IReadOnlyList<Uri>? AdditionalSources = null);

public static class Explainer
{
    public static Explanation? Find(string id, IEnumerable<TweakDefinition> tweaks, IEnumerable<TweakDefinition> repairs, MetricCatalog catalog,
        LocalEvidence? local = null)
    {
        var wanted = id.Trim();
        if (tweaks.FirstOrDefault(tweak => Same(tweak.Id, wanted)) is { } tweak)
            return OfTweak(tweak, ExplanationKind.Tweak, local);
        if (repairs.FirstOrDefault(repair => Same(repair.Id, wanted)) is { } repair)
            return OfTweak(repair, ExplanationKind.Repair, local);
        if (Same("display.vrr", wanted))
            return OfVrrGuide();
        return catalog.Find(wanted.ToUpperInvariant()) is { } metric ? OfMetric(metric) : null;
    }

    /// <summary>Every id that can be explained, tweaks first, then repairs, metrics and guides.</summary>
    public static IReadOnlyList<(string Id, ExplanationKind Kind)> AllIds(IEnumerable<TweakDefinition> tweaks, IEnumerable<TweakDefinition> repairs, MetricCatalog catalog) =>
    [
        .. tweaks.Select(tweak => (tweak.Id, ExplanationKind.Tweak)), .. repairs.Select(repair => (repair.Id, ExplanationKind.Repair)),
        .. catalog.Entries.Select(metric => (metric.Id, ExplanationKind.Metric)), ("display.vrr", ExplanationKind.Guide)
    ];

    /// <summary>Up to five ids that start with, or contain, what the user typed.</summary>
    public static IReadOnlyList<string> Suggest(string typed, IEnumerable<string> ids)
    {
        var text = typed.Trim();
        if (text.Length == 0)
            return [];
        var all = ids.ToArray();
        return all.Where(candidate => candidate.StartsWith(text, StringComparison.OrdinalIgnoreCase))
            .Concat(all.Where(candidate => candidate.Contains(text, StringComparison.OrdinalIgnoreCase))).Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToArray();
    }

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static Explanation OfTweak(TweakDefinition tweak, ExplanationKind kind, LocalEvidence? local)
    {
        var entry = local?.Latest(tweak.Id);
        var result = entry is null ? null : Strings.T("explain.localResult", entry.Verdict, entry.AverageFpsChange, entry.OnePercentLowChange, entry.Game,
            entry.MeasuredAt.ToString("d", System.Globalization.CultureInfo.GetCultureInfo(Strings.Language)));
        return new Explanation(tweak.Id, kind, tweak.DisplayName, tweak.DisplayDescription, tweak.Category, tweak.Source,
            (local?.Effective(tweak) ?? tweak.Evidence).ToString().ToLowerInvariant(), result, tweak.DisplayRisk, tweak.RequiresReboot,
            Compatibility(tweak.Compat), tweak.Actions.Select(action => action.Target).Distinct(StringComparer.Ordinal).ToArray(),
            Strings.T(kind == ExplanationKind.Repair ? "explain.reversal.repair" : "explain.reversal.tweak"));
    }

    private static Explanation OfMetric(MetricDefinition metric)
    {
        var area = Strings.T("metrics.area." + metric.Area);
        return new(metric.Id, ExplanationKind.Metric, Strings.T(metric.Name), Strings.T("explain.metricWhat", area, Strings.T(metric.Name), metric.Unit),
            area, null, metric.State.ToString().ToLowerInvariant(), null, null, null, null, [metric.DisplaySource], Strings.T("explain.reversal.metric"), metric.Unit,
            metric.Collector, metric.DeclaredReason is { } reason ? Strings.T(reason) : null);
    }

    private static Explanation OfVrrGuide()
    {
        var nvidiaSetup = new Uri("https://www.nvidia.com/content/Control-Panel-Help/vLatest/en-us/mergedProjects/nvdsp/To_use_variable_refresh_rates.htm");
        return new Explanation("display.vrr", ExplanationKind.Guide, Strings.T("explain.vrr.name"),
            string.Join(Environment.NewLine, Strings.T("explain.vrr.intro"), Strings.T("explain.vrr.nvidia"), Strings.T("explain.vrr.amd"),
                Strings.T("explain.vrr.intel"), Strings.T("explain.vrr.confirm")), Strings.T("explain.vrr.category"), nvidiaSetup, "documented", null,
            null, null, Strings.T("explain.vrr.compatibility"), [], Strings.T("explain.reversal.guide"), AdditionalSources:
            [
                new Uri("https://www.amd.com/en/resources/support-articles/faqs/DH3-013.html"),
                new Uri("https://cdrdv2-public.intel.com/729317/729317.pdf#page=9"),
                new Uri("https://www.nvidia.com/content/Control-Panel-Help/vLatest/en-us/mergedProjects/Display/Variable_Refresh_Rate.htm")
            ]);
    }

    /// <summary>"Windows 11 (build 26100 ou mais nova) · só desktop · sem anti-cheat de kernel", from the compat block.</summary>
    internal static string Compatibility(TweakCompatibility compat)
    {
        var parts = new List<string>();
        if (compat.Os is { } os)
        {
            var family = string.Join(" / ", os.Windows.Select(name => name == "win10" ? "Windows 10" : "Windows 11"));
            parts.Add(os.MinBuild is { } build ? Strings.T("explain.osBuild", family, build) : family);
            if (os.Editions is { } editions)
                parts.Add(string.Join(", ", editions));
        }
        if (compat.Hardware.Length > 0)
            parts.Add(string.Join(", ", compat.Hardware.Select(token => Strings.T("explain.hw." + token) is var text && text != "explain.hw." + token ? text : token)));
        if (compat.AntiCheat.Length > 0)
            parts.Add(Strings.T("explain.antiCheat", string.Join(", ", compat.AntiCheat)));
        return parts.Count == 0 ? Strings.T("explain.anyPc") : string.Join(" · ", parts);
    }
}
