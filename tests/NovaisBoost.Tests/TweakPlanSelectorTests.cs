using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class TweakPlanSelectorTests
{
    [Theory]
    [InlineData(TweakOutcomeReason.Hardware)]
    [InlineData(TweakOutcomeReason.AntiCheat)]
    [InlineData(TweakOutcomeReason.WindowsVersion)]
    [InlineData(TweakOutcomeReason.Level)]
    [InlineData(TweakOutcomeReason.Experimental)]
    [InlineData(TweakOutcomeReason.UserDeselected)]
    [InlineData(TweakOutcomeReason.Unreadable)]
    public void SelectionStoresAnExcludedTweakWithItsTypedReason(TweakOutcomeReason expectedReason)
    {
        var tweak = TweakCatalog.LoadEmbedded()[0] with
        {
            Id = "excluded-fixture",
            Level = TweakLevel.Safe,
            Evidence = TweakEvidence.Documented
        };
        var candidates = new[] { tweak };
        var maxLevel = TweakLevel.Extreme;
        Func<TweakDefinition, TweakOutcomeReason?>? blocked = null;
        Func<TweakDefinition, bool>? proven = null;
        IReadOnlySet<string>? deselected = null;

        switch (expectedReason)
        {
            case TweakOutcomeReason.Hardware:
            case TweakOutcomeReason.AntiCheat:
            case TweakOutcomeReason.WindowsVersion:
            case TweakOutcomeReason.Unreadable:
                blocked = _ => expectedReason;
                break;
            case TweakOutcomeReason.Level:
                candidates = [tweak with { Level = TweakLevel.Extreme }];
                maxLevel = TweakLevel.Competitive;
                break;
            case TweakOutcomeReason.Experimental:
                proven = _ => false;
                break;
            case TweakOutcomeReason.UserDeselected:
                deselected = new HashSet<string>([tweak.Id], StringComparer.Ordinal);
                break;
        }

        var plan = TweakPlanSelector.Select(candidates, maxLevel, blocked, proven, deselected);

        Assert.Empty(plan.Included);
        var exclusion = Assert.Single(plan.Excluded);
        Assert.Equal(tweak.Id, exclusion.Tweak.Id);
        Assert.Equal(TweakOutcomeStatus.Skipped, exclusion.Outcome.Status);
        Assert.Equal(expectedReason, exclusion.Outcome.Reason);
    }

    [Fact]
    public void EligibleTweakRemainsInThePlan()
    {
        var tweak = TweakCatalog.LoadEmbedded()[0];

        var plan = TweakPlanSelector.Select([tweak], TweakLevel.Extreme);

        Assert.Same(tweak, Assert.Single(plan.Included));
        Assert.Empty(plan.Excluded);
    }
}
