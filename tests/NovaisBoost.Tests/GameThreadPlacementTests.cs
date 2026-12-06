using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class GameThreadPlacementTests
{
    [Fact]
    public void DualCcdX3dCountsKnownGameSwitchesByObservedL3Domain()
    {
        var analyzer = new GameThreadPlacementAccumulator(X3dModel(), DualCcdTopology(), [Game(), Obs()]);
        var kernel = new KernelLatencyAccumulator(analyzer);
        for (var index = 0; index < 90; index++)
            kernel.Add(Switch(index, processor: 2, process: "cs2.exe"));
        for (var index = 90; index < 100; index++)
            kernel.Add(Switch(index, processor: 0, process: "cs2.exe"));
        kernel.Add(Switch(100, processor: 0, process: "obs64.exe"));

        var report = kernel.Build(TimeSpan.FromSeconds(20));
        var game = Assert.Single(report.GamePlacement!.Games);
        Assert.Equal("x3d-vcache", report.GamePlacement.PlacementClass);
        Assert.Equal(100, game.ContextSwitches);
        Assert.Equal(90, game.PreferredSwitches);
        Assert.Equal(10, game.OutsidePreferredPercent, 9);
        Assert.Equal("game-placement-vcache", Assert.Single(report.GamePlacement.Findings).Id);
        Assert.Equal(FindingCategory.Power, report.GamePlacement.Findings[0].Category);
        Assert.Equal(10, ExistingMetrics.DriverLatency(report, DateTimeOffset.UnixEpoch)
            .Single(sample => sample.MetricId == "CP-21").Value);
    }

    [Fact]
    public void HybridCpuReportsECoreEntriesAndUsesThresholdAndMinimumSample()
    {
        var analyzer = new GameThreadPlacementAccumulator(HybridModel(), HybridTopology(), [Game()]);
        for (var index = 0; index < 99; index++)
            analyzer.Add(Switch(index, processor: index < 10 ? 0 : 2, process: "cs2"));
        var belowMinimum = analyzer.Build()!;
        Assert.Equal(10d / 99 * 100, Assert.Single(belowMinimum.Games).OutsidePreferredPercent, 9);
        Assert.Empty(belowMinimum.Findings);

        analyzer.Add(Switch(100, processor: 0, process: "cs2"));
        var report = analyzer.Build()!;
        Assert.Equal("hybrid-p-core", report.PlacementClass);
        Assert.Equal("game-placement-e-core", Assert.Single(report.Findings).Id);
    }

    [Fact]
    public void HybridRuleDoesNotFireAtOrBelowFivePercent()
    {
        var analyzer = new GameThreadPlacementAccumulator(HybridModel(), HybridTopology(), [Game()]);
        for (var index = 0; index < 100; index++)
            analyzer.Add(Switch(index, processor: index < 5 ? 0 : 2, process: "cs2"));

        var report = analyzer.Build()!;
        Assert.Equal(5, Assert.Single(report.Games).OutsidePreferredPercent, 9);
        Assert.Empty(report.Findings);
    }

    [Fact]
    public void UnknownProcessesProcessorsAndUnverifiableTopologiesAreIgnored()
    {
        var analyzer = new GameThreadPlacementAccumulator(X3dModel(), DualCcdTopology(), [Game()]);
        analyzer.Add(Switch(1, processor: 0, process: "unknown.exe"));
        analyzer.Add(Switch(2, processor: 99, process: "cs2.exe"));
        analyzer.Add(Switch(3, processor: 0, process: null));
        analyzer.Add(Switch(4, processor: 0, process: "obs64.exe"));
        Assert.Empty(analyzer.Build()!.Games);

        var unknownModel = new GameThreadPlacementAccumulator(null, DualCcdTopology(), [Game()]);
        Assert.False(unknownModel.IsAvailable);
        Assert.Null(unknownModel.Build());

        var multiGroup = new GameThreadPlacementAccumulator(X3dModel(), DualCcdMultiGroupTopology(), [Game()]);
        Assert.False(multiGroup.IsAvailable);
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    public void PlacementMessagesExistInBothLanguages(string language)
    {
        Assert.NotEqual("kernel.gamePlacementDetail", Strings.In(language, "kernel.gamePlacementDetail"));
        Assert.NotEqual("kernel.gamePlacementAdvice", Strings.In(language, "kernel.gamePlacementAdvice"));
        Assert.NotEqual("kernel.gamePlacementUnavailable", Strings.In(language, "kernel.gamePlacementUnavailable"));
    }

    private static KernelEvent Switch(int thread, int processor, string? process) =>
        new(KernelEventKind.ContextSwitch, 0, ThreadId: thread + 1, Processor: processor,
            ProcessId: 40, ProcessName: process, OldThreadId: thread);

    private static GameDefinition Game() => new("cs2", "Counter-Strike 2", ["cs2.exe"], "VAC", null, [], []);
    private static GameDefinition Obs() => new("obs", "OBS Studio", ["obs64.exe"], "none", null, [], []);

    private static CpuModelMatch X3dModel() => new("Ryzen 9 7950X3D", "AMD", "Zen 4", CpuSegment.Desktop,
        ExpectedCpuTopology.AsymmetricCache, true, true, "fixture", new Uri("https://example.invalid/cpu"));

    private static CpuModelMatch HybridModel() => new("Intel Core Ultra 7", "Intel", "Core Ultra", CpuSegment.Desktop,
        ExpectedCpuTopology.Hybrid, false, true, "fixture", new Uri("https://example.invalid/cpu"));

    private static CpuTopology DualCcdTopology()
    {
        var sets = new[]
        {
            new CpuSetInfo(10, 0, 0, 0, 0, 0), new CpuSetInfo(11, 0, 0, 0, 1, 1),
            new CpuSetInfo(12, 0, 1, 0, 2, 2), new CpuSetInfo(13, 0, 1, 0, 3, 3)
        };
        return new CpuTopology(sets, new Dictionary<byte, long>(),
            new Dictionary<(ushort, byte), long> { [(0, 0)] = 32L << 20, [(0, 1)] = 96L << 20 });
    }

    private static CpuTopology HybridTopology() => new(
        [new CpuSetInfo(10, 0, 0, 0, 0, 0), new CpuSetInfo(11, 0, 0, 0, 1, 1),
            new CpuSetInfo(12, 1, 0, 0, 2, 2), new CpuSetInfo(13, 1, 0, 0, 3, 3)],
        new Dictionary<byte, long> { [0] = 32L << 20 });

    private static CpuTopology DualCcdMultiGroupTopology() => new(
        [new CpuSetInfo(10, 0, 0, 0, 0, 0), new CpuSetInfo(11, 0, 0, 1, 0, 1)],
        new Dictionary<byte, long>(), new Dictionary<(ushort, byte), long> { [(0, 0)] = 32L << 20, [(0, 1)] = 96L << 20 });
}
