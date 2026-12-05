using NovaisBoost.Core;

namespace NovaisBoost.Tests;

[Collection(LanguageSensitiveTests.Name)]
public sealed class GuidedSetupTests
{
    [Fact]
    public void FollowsTheSixStepsOfThePlanAndAsksAtMostThreeQuestions()
    {
        Assert.Equal([GuidedStep.Terms, GuidedStep.Diagnosis, GuidedStep.Recommendation, GuidedStep.Review, GuidedStep.Apply, GuidedStep.Prove], GuidedSetup.Steps);
        Assert.Equal(3, GuidedSetup.Decisions);
        Assert.True(GuidedSetup.Decisions <= GuidedSetup.MaxDecisions);
        Assert.False(GuidedSetup.IsDecision(GuidedStep.Review));
    }

    [Fact]
    public void RecommendsTheSafeLevelAndIsOfferedUntilFinished()
    {
        Assert.Equal(TweakLevel.Safe, GuidedSetup.RecommendedLevel);
        Assert.True(GuidedSetup.ShouldOffer(AppSettings.Default));
        Assert.False(GuidedSetup.ShouldOffer(AppSettings.Default with { GuidedSetupDone = true }));
        Assert.Equal(true, AppSettings.Parse(AppSettings.Default with { GuidedSetupDone = true } is var done ? done.Serialize() : "").GuidedSetupDone);
    }

    [Fact]
    public void EveryStepHasATextInBothLanguages()
    {
        foreach (var language in Strings.Languages)
            foreach (var step in GuidedSetup.Steps)
            {
                var key = "guided.step." + step.ToString().ToLowerInvariant();
                Assert.NotEqual(key, Strings.In(language, key));
            }
    }
}
