namespace NovaisBoost.Core;

public enum TweakOutcomeStatus
{
    AppliedVerified,
    AppliedUnverified,
    AlreadySet,
    Skipped,
    Failed,
    Reverted
}

public enum TweakOutcomeReason
{
    Hardware,
    AntiCheat,
    WindowsVersion,
    Level,
    Experimental,
    UserDeselected,
    Unreadable,
    ManagedPc
}

/// <summary>A stable, machine-readable result for one tweak in an optimization run.</summary>
public sealed record TweakOutcome(
    string TweakId,
    TweakOutcomeStatus Status,
    TweakOutcomeReason? Reason = null,
    TweakValueOutcome[]? Values = null,
    string? Error = null);

public sealed record TweakValueOutcome(
    string Target,
    string ValueBefore,
    string ValueExpected,
    string? ValueAfter,
    bool? Verified,
    TweakOutcomeReason? Reason = null,
    string? Error = null);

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
