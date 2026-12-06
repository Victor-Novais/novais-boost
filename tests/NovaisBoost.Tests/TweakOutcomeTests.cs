using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class TweakOutcomeTests
{
    [Theory]
    [InlineData(TweakOutcomeStatus.AppliedVerified)]
    [InlineData(TweakOutcomeStatus.AppliedUnverified)]
    [InlineData(TweakOutcomeStatus.AlreadySet)]
    [InlineData(TweakOutcomeStatus.Skipped)]
    [InlineData(TweakOutcomeStatus.Failed)]
    [InlineData(TweakOutcomeStatus.Reverted)]
    public void OutcomePreservesItsTypedStatus(TweakOutcomeStatus status)
    {
        TweakOutcomeReason? reason = status == TweakOutcomeStatus.Skipped ? TweakOutcomeReason.Hardware : null;
        var outcome = new TweakOutcome("game-mode", status, reason);

        Assert.Equal("game-mode", outcome.TweakId);
        Assert.Equal(status, outcome.Status);
        Assert.Equal(reason, outcome.Reason);
    }

    [Theory]
    [InlineData(TweakOutcomeReason.Hardware)]
    [InlineData(TweakOutcomeReason.AntiCheat)]
    [InlineData(TweakOutcomeReason.WindowsVersion)]
    [InlineData(TweakOutcomeReason.Level)]
    [InlineData(TweakOutcomeReason.Experimental)]
    [InlineData(TweakOutcomeReason.UserDeselected)]
    [InlineData(TweakOutcomeReason.Unreadable)]
    public void OutcomePreservesItsTypedReason(TweakOutcomeReason reason)
    {
        var outcome = new TweakOutcome("game-mode", TweakOutcomeStatus.Skipped, reason);

        Assert.Equal(TweakOutcomeStatus.Skipped, outcome.Status);
        Assert.Equal(reason, outcome.Reason);
    }
}
