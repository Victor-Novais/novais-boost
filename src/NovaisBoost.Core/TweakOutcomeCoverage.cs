namespace NovaisBoost.Core;

/// <summary>Whether every tweak considered by a plan has a recorded outcome.</summary>
public sealed record TweakOutcomeCoverage(
    int PlannedAdjustments,
    int KnownResults,
    int ResultsKnownPercent,
    bool ExecutionComplete,
    string[] MissingTweakIds)
{
    public static TweakOutcomeCoverage Calculate(IEnumerable<string> plannedTweakIds, IEnumerable<TweakOutcome> outcomes)
    {
        var planned = plannedTweakIds.Distinct(StringComparer.Ordinal).ToArray();
        var plannedSet = planned.ToHashSet(StringComparer.Ordinal);
        var known = outcomes.Select(outcome => outcome.TweakId)
            .Where(plannedSet.Contains)
            .ToHashSet(StringComparer.Ordinal);
        var missing = planned.Where(id => !known.Contains(id)).ToArray();
        var knownCount = planned.Length - missing.Length;
        var percent = planned.Length == 0 ? 100 : (int)(knownCount * 100L / planned.Length);
        return new(planned.Length, knownCount, percent, missing.Length == 0, missing);
    }
}
