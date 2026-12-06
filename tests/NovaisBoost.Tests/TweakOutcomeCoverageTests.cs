using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class TweakOutcomeCoverageTests
{
    [Fact]
    public void MissingOutcomeMarksExecutionIncompleteAndListsTheTweak()
    {
        var coverage = TweakOutcomeCoverage.Calculate(
            ["applied", "missing"],
            [new TweakOutcome("applied", TweakOutcomeStatus.AppliedVerified)]);

        Assert.Equal(2, coverage.PlannedAdjustments);
        Assert.Equal(1, coverage.KnownResults);
        Assert.Equal(50, coverage.ResultsKnownPercent);
        Assert.False(coverage.ExecutionComplete);
        Assert.Equal("missing", Assert.Single(coverage.MissingTweakIds));
    }

    [Fact]
    public void AFailureIsAKnownOutcomeAndDuplicateIdsDoNotInflateCoverage()
    {
        var coverage = TweakOutcomeCoverage.Calculate(
            ["failed", "failed"],
            [new TweakOutcome("failed", TweakOutcomeStatus.Failed, Error: "fixture"),
             new TweakOutcome("not-planned", TweakOutcomeStatus.AppliedVerified)]);

        Assert.Equal(1, coverage.PlannedAdjustments);
        Assert.Equal(1, coverage.KnownResults);
        Assert.Equal(100, coverage.ResultsKnownPercent);
        Assert.True(coverage.ExecutionComplete);
        Assert.Empty(coverage.MissingTweakIds);
    }

    [Fact]
    public void EmptyPlanIsComplete()
    {
        var coverage = TweakOutcomeCoverage.Calculate([], []);

        Assert.Equal(100, coverage.ResultsKnownPercent);
        Assert.True(coverage.ExecutionComplete);
    }
}
