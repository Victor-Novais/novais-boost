using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

[Collection(LanguageSensitiveTests.Name)]
public sealed class CommunityTests : IDisposable
{
    private readonly string _previousLanguage = Strings.Language;

    public CommunityTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_previousLanguage);

    private static HardwareSnapshot Pc() => new(
        DateTimeOffset.Now, new OsInfo("Microsoft Windows 11 Pro", "26200", "25H2", TimeSpan.Zero, false, false),
        new CpuInfo("AMD Ryzen 5 7600X 6-Core Processor", "AuthenticAMD", 6, 12, 4700),
        [new GpuInfo("NVIDIA GeForce RTX 4070", "32.0", null, null, null), new GpuInfo("AMD Radeon(TM) Graphics", "31.0", null, null, null)],
        new MemoryInfo(32L << 30, 16L << 30, [new MemoryModule("DIMM_A2", 16L << 30, 6000, 6000, MemoryKind.Ddr5, "Kingston", "KF560C36"),
            new MemoryModule("DIMM_B2", 16L << 30, 6000, 6000, MemoryKind.Ddr5, "Kingston", "KF560C36")]),
        new BoardInfo("ASUS", "TUF GAMING B650-PLUS", "3024", null), [], [], [], [], null, new SystemFlags(null, null, null, null), [], []);

    private static LocalEvidenceEntry Entry(string id) =>
        new(id, "Energia", "Counter-Strike 2", Verdict.RealGain, 4.2345, 6.789, 2.1, 9.9, new DateTimeOffset(2026, 11, 27, 21, 14, 3, TimeSpan.Zero));

    [Fact]
    public void PayloadHasOnlyHardwareModelsAndTheRelativeResult()
    {
        var result = Community.Build(Pc(), [Entry("power-plan"), Entry("power-throttling-off")], "1.3.0");
        Assert.Equal("AMD Ryzen 5 7600X", result.Cpu);
        Assert.Equal("NVIDIA GeForce RTX 4070", result.Gpu);
        Assert.Equal((32, 6000), (result.RamGb, result.RamMts));
        Assert.Equal("2026-11", result.Month);
        Assert.Equal(["power-plan", "power-throttling-off"], result.Tweaks);
        Assert.Equal(6.79, result.OnePercentLowChange);

        var json = Community.ToJson(result);
        foreach (var personal in new[] { "Kingston", "KF560C36", "ASUS", "TUF", Environment.UserName, Environment.MachineName, "21:14" })
            if (personal.Length >= 3)
                Assert.DoesNotContain(personal, json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PayloadHandlesMissingHardwareAndUsesFastestMemoryModule()
    {
        var pc = Pc();
        var entries = new[] { Entry("power-plan") };
        var integratedOnly = pc with
        {
            Gpus = [pc.Gpus[1]],
            Memory = pc.Memory! with
            {
                Modules = [pc.Memory.Modules[0] with { ConfiguredMts = 3600 }, pc.Memory.Modules[1] with { ConfiguredMts = 6000 }]
            }
        };
        var integratedResult = Community.Build(integratedOnly, entries, "1.3.0");
        Assert.Equal("AMD Radeon Graphics", integratedResult.Gpu);
        Assert.Equal(6000, integratedResult.RamMts);

        var integratedListedFirst = pc with { Gpus = [pc.Gpus[1], pc.Gpus[0]] };
        Assert.Equal("NVIDIA GeForce RTX 4070", Community.Build(integratedListedFirst, entries, "1.3.0").Gpu);

        var withoutHardware = pc with { Gpus = [], Memory = null };
        var missingResult = Community.Build(withoutHardware, entries, "1.3.0");
        Assert.Equal("desconhecido", missingResult.Gpu);
        Assert.Equal((0, 0), (missingResult.RamGb, missingResult.RamMts));
    }

    [Fact]
    public void PayloadRequiresAtLeastOneLocalResult()
    {
        var error = Assert.Throws<ArgumentException>(() => Community.Build(Pc(), [], "1.3.0"));
        Assert.Equal("Sem resultado para enviar. (Parameter 'entries')", error.Message);
    }

    [Theory]
    [InlineData("Intel(R) Core(TM) i7-14700K", "Intel Core i7-14700K")]
    [InlineData("AMD Ryzen 7 7800X3D 8-Core Processor", "AMD Ryzen 7 7800X3D")]
    [InlineData("Intel(R) Core(TM) i5-9400F CPU @ 2.90GHz", "Intel Core i5-9400F")]
    [InlineData(null, "desconhecido")]
    public void ModelNames(string? raw, string expected) => Assert.Equal(expected, Community.Model(raw));

    [Fact]
    public void LongModelsAreCappedAfterWhitespaceNormalization()
    {
        var model = Community.Model(new string('x', 61));
        Assert.Equal(60, model.Length);
        Assert.Equal(new string('x', 60), model);
    }

    [Fact]
    public void PromotionNeedsThirtyResultsAndAnIntervalAboveZero()
    {
        Assert.True(Community.IsProven(new("x", 214, 3.1, 1.8, 4.4)));
        Assert.False(Community.IsProven(new("x", 29, 3.1, 1.8, 4.4)));
        Assert.False(Community.IsProven(new("x", 500, 1.0, -0.2, 2.2)));
        Assert.True(Community.IsProvenWorse(new("x", 40, -3, -5, -1)));
        Assert.True(Community.IsProven(new("x", 30, 2, 0.01, 4)));
        Assert.False(Community.IsProven(new("x", 30, 2, 0, 4)));
        Assert.False(Community.IsProvenWorse(new("x", 29, -3, -5, -1)));
        Assert.False(Community.IsProvenWorse(new("x", 30, -3, -5, 0)));
        Assert.True(Community.IsProvenWorse(new("x", 30, -3, -5, -0.01)));
        var originalLanguage = Strings.Language;
        try
        {
            var evidence = new CommunityEvidence("x", 214, 3.1, 1.8, 4.4);
            Strings.Use(Strings.Portuguese);
            var portuguese = Community.Describe(evidence);
            Assert.Equal("Evidência da comunidade em 214 PCs com hardware semelhante. O resultado deste PC ainda não foi medido.", portuguese);
            Assert.DoesNotContain('%', portuguese);

            Strings.Use(Strings.English);
            var english = Community.Describe(evidence);
            Assert.Equal("Community evidence from 214 PCs with similar hardware. Results on this PC have not been measured.", english);
            Assert.DoesNotContain('%', english);
        }
        finally
        {
            Strings.Use(originalLanguage);
        }
    }

    [Fact]
    public void CommunityEvidenceAffectsTheLevelsButThisPcWins()
    {
        var tweaks = TweakCatalog.LoadEmbedded();
        var experimental = tweaks.Single(tweak => tweak.Id == "timer-resolution");
        var proven = new Dictionary<string, CommunityEvidence> { ["timer-resolution"] = new("timer-resolution", 120, 2.5, 1.1, 3.9) };
        Assert.DoesNotContain(TweakLevels.Select(tweaks, TweakLevel.Extreme), tweak => tweak.Id == experimental.Id);
        Assert.DoesNotContain(TweakLevels.Select(tweaks, TweakLevel.Extreme, LocalEvidence.Empty, proven), tweak => tweak.Id == experimental.Id);

        var worse = new Dictionary<string, CommunityEvidence> { ["power-plan"] = new("power-plan", 60, -4, -6, -2) };
        Assert.DoesNotContain(TweakLevels.Select(tweaks, TweakLevel.Extreme, LocalEvidence.Empty, worse), tweak => tweak.Id == "power-plan");
        Assert.Contains(TweakLevels.Select(tweaks, TweakLevel.Extreme, LocalEvidence.Empty.With([Entry("power-plan")]), worse),
            tweak => tweak.Id == "power-plan");
    }

    [Fact]
    public void EvidenceJsonAndSettings()
    {
        var evidence = Community.ParseEvidence("""[ { "tweak": "power-plan", "samples": 31, "onePercentLowChange": 2.0, "ciLowPercent": 0.5, "ciHighPercent": 3.5 } ]""");
        Assert.Equal(31, Assert.Single(evidence).Samples);
        Assert.Empty(Community.ParseEvidence("null"));
        Assert.False(AppSettings.Parse("{}").CommunityOrDefault.Enabled);
        Assert.Throws<InvalidDataException>(() => AppSettings.Parse("""{ "community": { "endpoint": "http://x" } }"""));
    }

    [Fact]
    public void ClassEstimateRequiresMatchingCoarseClassThirtySamplesAndPositiveLowerBound()
    {
        var matching = Summary("AMD CPU + NVIDIA GPU", 30, 4.2, 1.1, 7.3);
        var estimate = Community.ExpectedGain([matching], "AMD Ryzen 5 7600X", "NVIDIA RTX 4070", "game-mode");

        Assert.NotNull(estimate);
        Assert.Equal(("AMD CPU + NVIDIA GPU", "game-mode", 30),
            (estimate.HardwareClass, estimate.Tweak, estimate.Samples));
        Assert.Equal((4.2, 1.1, 7.3), (estimate.OnePercentLowChange, estimate.CiLowPercent, estimate.CiHighPercent));
        var sample = Community.ExpectedGainSample(estimate, DateTimeOffset.UnixEpoch);
        Assert.Equal("GN-03", sample?.MetricId);
        Assert.Equal(MetricQuality.Estimated, sample?.Quality);
        Assert.Equal("Anonymous community 1% low evidence for a coarse CPU/GPU vendor class; N >= 30 and 95% CI lower bound > 0", sample?.Source);
        Assert.Equal("community-gain-evidence", sample?.Dimension);
        Assert.Contains("evidência coletiva", sample?.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("não medida neste PC", sample?.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("RTX 4070", sample?.Text, StringComparison.OrdinalIgnoreCase);
        var previousLanguage = Strings.Language;
        try
        {
            Strings.Use(Strings.Portuguese);
            Assert.StartsWith("Evidência coletiva, não medida neste PC:", Community.DescribeExpectedGain(estimate), StringComparison.Ordinal);
            Strings.Use(Strings.English);
            Assert.StartsWith("Community evidence, not measured on this PC:", Community.DescribeExpectedGain(estimate), StringComparison.Ordinal);
        }
        finally
        {
            Strings.Use(previousLanguage);
        }
    }

    [Fact]
    public void ClassEstimateHidesLowSampleZeroCrossingMismatchedAndAmbiguousEvidence()
    {
        Assert.Null(Community.ExpectedGain([Summary("AMD CPU + NVIDIA GPU", 29, 5, 1, 8)], "AMD Ryzen", "NVIDIA RTX", "game-mode"));
        Assert.Null(Community.ExpectedGain([Summary("AMD CPU + NVIDIA GPU", 30, 5, 0, 8)], "AMD Ryzen", "NVIDIA RTX", "game-mode"));
        Assert.Null(Community.ExpectedGain([Summary("Intel CPU + NVIDIA GPU", 30, 5, 1, 8)], "AMD Ryzen", "NVIDIA RTX", "game-mode"));
        Assert.Null(Community.ExpectedGain([Summary("AMD CPU + NVIDIA GPU", 30, 5, 1, 8, "other-tweak")], "AMD Ryzen", "NVIDIA RTX", "game-mode"));
        Assert.Null(Community.ExpectedGain(
            [Summary("AMD CPU + NVIDIA GPU", 30, 5, 1, 8), Summary("AMD CPU + NVIDIA GPU", 30, 5, 1, 8)],
            "AMD Ryzen", "NVIDIA RTX", "game-mode"));
        Assert.Null(Community.ExpectedGain([Summary("AMD CPU + NVIDIA GPU", 30, 5, 1, 0.5)], "AMD Ryzen", "NVIDIA RTX", "game-mode"));
        Assert.Null(Community.ExpectedGainSample(null, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void CollectiveSummaryParserReadsOnlyCoarseClassAggregates()
    {
        const string json = """[{"class":"AMD CPU + NVIDIA GPU","results":40,"tweaks":[{"tweak":"game-mode","samples":35,"onePercentLowChange":4.2,"ciLowPercent":1.1,"ciHighPercent":7.3}]}]""";
        var summary = Assert.Single(Community.ParseClassSummaries(json));
        Assert.Equal("AMD CPU + NVIDIA GPU", summary.HardwareClass);
        Assert.Equal(40, summary.Results);
        Assert.Equal(35, Assert.Single(summary.Tweaks).Samples);
        Assert.Equal("Outro CPU + Outro GPU", Community.HardwareClass(null, null));
        Assert.Empty(Community.ParseClassSummaries("null"));
    }

    [Theory]
    [InlineData("Intel Core i7-14700K", "NVIDIA GeForce RTX 4070", "Intel CPU + NVIDIA GPU")]
    [InlineData("AMD Ryzen 7 7800X3D", "AMD Radeon RX 7900 XTX", "AMD CPU + AMD GPU")]
    [InlineData("Qualcomm Snapdragon X Elite", "Intel Arc A770", "Qualcomm CPU + Intel GPU")]
    [InlineData("Unknown processor", "Unknown graphics adapter", "Outro CPU + Outro GPU")]
    public void HardwareClassesKeepTheVendorLabelsAndSeparators(string cpu, string gpu, string expected)
    {
        Assert.Equal(expected, Community.HardwareClass(cpu, gpu));
    }

    [Fact]
    public void PositiveDegenerateConfidenceIntervalStillProvesCollectiveGain()
    {
        var estimate = Community.ExpectedGain(
            [Summary("AMD CPU + NVIDIA GPU", 30, 2, 1, 1)], "AMD Ryzen", "NVIDIA RTX", "game-mode");

        Assert.NotNull(estimate);
        Assert.Equal((1, 1), (estimate.CiLowPercent, estimate.CiHighPercent));
    }

    private static CommunityClassSummary Summary(string hardwareClass, int samples, double change,
        double ciLow, double ciHigh, string tweak = "game-mode") =>
        new(hardwareClass, samples, [new(tweak, samples, change, ciLow, ciHigh)]);
}
