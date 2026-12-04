using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class LaboratoryTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void EmbeddedScenariosContainEightRepeatableFiveRoundPlans()
    {
        var scenarios = DataCatalog.BenchScenarios();

        Assert.Equal(8, scenarios.Count);
        Assert.All(scenarios, scenario =>
        {
            Assert.InRange(scenario.DurationSeconds, 30, 300);
            Assert.Equal(10, scenario.WarmupSeconds);
            Assert.Equal(5, scenario.Rounds);
            Assert.False(string.IsNullOrWhiteSpace(scenario.Scene));
        });
    }

    [Fact]
    public void PromotionNeedsTwoGainClassesAndRejectsAnyWorseClass()
    {
        var observations = new[]
        {
            Observation("LAB-2", "amd-nvidia", Verdict.RealGain),
            Observation("LAB-3", "intel-amd", Verdict.RealGain),
            Observation("LAB-6", "weak-sata", Verdict.Worse)
        };

        var decision = LabEvidence.Decide("energia", "all", observations);

        Assert.Equal("blocked", decision.Status);
        Assert.Contains("piora", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void AllNoiseIsMovedOutOfAutomaticLevels()
    {
        var decision = LabEvidence.Decide("energia", "all", [
            Observation("LAB-2", "amd-nvidia", Verdict.WithinNoise),
            Observation("LAB-3", "intel-amd", Verdict.WithinNoise)]);

        Assert.Equal("custom", decision.Status);
    }

    private static LabObservation Observation(string machine, string hardware, Verdict verdict) =>
        new(machine, hardware, "energia", "cs2-demo", verdict, 2, 3, 1, 5, At);
}
