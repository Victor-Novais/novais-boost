namespace NovaisBoost.Core;

public sealed record BenchScenario(string Id, string Game, string Executable, string Scene, int DurationSeconds,
    int WarmupSeconds, int Rounds, bool RequiresReboot);

public sealed record LabObservation(string Machine, string HardwareClass, string Group, string Scenario,
    Verdict Verdict, double AverageFpsChange, double OnePercentLowChange, double CiLowPercent, double CiHighPercent,
    DateTimeOffset MeasuredAt);

public sealed record LabPromotionDecision(string Group, string HardwareClass, string Status, string Reason,
    IReadOnlyList<LabObservation> Observations);

public static class LabEvidence
{
    /// <summary>F26.5/F26.6: promotion requires two real-gain classes and no proven loss in any tested class.</summary>
    public static LabPromotionDecision Decide(string group, string hardwareClass, IEnumerable<LabObservation> observations)
    {
        var relevant = observations.Where(observation => observation.Group == group).ToArray();
        if (relevant.Length == 0)
            return new(group, hardwareClass, "pending", global::NovaisBoost.Core.Strings.T("legacy.ab7d1a84514b4ab3"), relevant);

        var classes = relevant.Where(observation => observation.Verdict == Verdict.RealGain)
            .Select(observation => observation.HardwareClass).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        if (relevant.Any(observation => observation.Verdict == Verdict.Worse))
            return new(group, hardwareClass, "blocked", global::NovaisBoost.Core.Strings.T("legacy.751f5abb68a991a1"), relevant);
        if (classes >= 2)
            return new(group, hardwareClass, "measured", global::NovaisBoost.Core.Strings.T("legacy.fbfe8178cdf4cb1c", ((object?)(classes) ?? string.Empty)), relevant);
        if (relevant.All(observation => observation.Verdict == Verdict.WithinNoise))
            return new(group, hardwareClass, "custom", global::NovaisBoost.Core.Strings.T("legacy.eaa154eac32c620b"), relevant);
        return new(group, hardwareClass, "pending", global::NovaisBoost.Core.Strings.T("legacy.33ae31fdb76f0ab0", ((object?)(classes) ?? string.Empty)), relevant);
    }

    public static IReadOnlyList<LabPromotionDecision> DecideAll(IEnumerable<LabObservation> observations) => observations
        .GroupBy(observation => (observation.Group, observation.HardwareClass))
        .Select(group => Decide(group.Key.Group, group.Key.HardwareClass, group))
        .OrderBy(decision => decision.Group, StringComparer.Ordinal)
        .ThenBy(decision => decision.HardwareClass, StringComparer.Ordinal)
        .ToArray();
}

public static partial class DataCatalog
{
    public static IReadOnlyList<BenchScenario> BenchScenarios() => Load<BenchScenario[]>("bench-scenarios.json");
}
