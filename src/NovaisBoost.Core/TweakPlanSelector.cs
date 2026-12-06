namespace NovaisBoost.Core;

public sealed record TweakPlanExclusion(TweakDefinition Tweak, TweakOutcome Outcome);

public sealed record TweakPlan(
    IReadOnlyList<TweakDefinition> Included,
    IReadOnlyList<TweakPlanExclusion> Excluded);

public static class TweakPlanSelector
{
    public static TweakPlan Select(
        IEnumerable<TweakDefinition> candidates,
        TweakLevel maximumLevel,
        Func<TweakDefinition, TweakOutcomeReason?>? blockingReason = null,
        Func<TweakDefinition, bool>? isProven = null,
        IReadOnlySet<string>? deselected = null)
    {
        var included = new List<TweakDefinition>();
        var excluded = new List<TweakPlanExclusion>();

        foreach (var tweak in candidates)
        {
            TweakOutcomeReason? reason = deselected?.Contains(tweak.Id) == true
                ? TweakOutcomeReason.UserDeselected
                : blockingReason?.Invoke(tweak) ??
                    (tweak.Level > maximumLevel
                        ? TweakOutcomeReason.Level
                        : !(isProven?.Invoke(tweak) ?? tweak.IsProven)
                            ? TweakOutcomeReason.Experimental
                            : null);

            if (reason is { } exclusionReason)
            {
                excluded.Add(new(tweak, new TweakOutcome(tweak.Id, TweakOutcomeStatus.Skipped, exclusionReason)));
                continue;
            }

            included.Add(tweak);
        }

        return new(included, excluded);
    }
}
