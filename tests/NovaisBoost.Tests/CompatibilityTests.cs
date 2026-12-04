using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class CompatibilityTests
{
    private static HardwareSnapshot Pc(string cpu = "AMD Ryzen 5 7600X 6-Core Processor", bool laptop = false, params string[] gpus) => new(
        DateTimeOffset.Now,
        new OsInfo("Windows 11", "26200", "25H2", TimeSpan.Zero, laptop, false),
        new CpuInfo(cpu, "AuthenticAMD", 6, 12, 4700),
        (gpus.Length == 0 ? ["NVIDIA GeForce RTX 4070"] : gpus).Select(name => new GpuInfo(name, null, null, null, null)).ToArray(),
        null, null, [], [], [], [], null, new SystemFlags(null, null, null, null), [], []);

    private static CpuTopology HomogeneousTopology() => new([], new Dictionary<byte, long> { [0] = 32L << 20 });
    private static CpuTopology DualCacheTopology() => new([], new Dictionary<byte, long>(), new Dictionary<(ushort Group, byte Llc), long>
    {
        [(0, 0)] = 32L << 20, [(0, 1)] = 96L << 20
    });
    private static string? Check(HardwareSnapshot pc, params string[] tokens) =>
        Compatibility.Check(new TweakCompatibility(tokens, []), pc, HomogeneousTopology());

    [Fact]
    public void L3TopologyBlocksThePowerPlanWhenAsymmetricAndAllowsItWhenUniform()
    {
        var compatibility = new TweakCompatibility(["desktop", "not-dual-ccd-x3d"], []);
        Assert.Null(Compatibility.Check(compatibility, Pc("AMD Ryzen 9 7950X3D 16-Core Processor"), HomogeneousTopology()));
        Assert.Contains("CCDs", Compatibility.Check(compatibility, Pc("AMD Ryzen 7 7800X3D 8-Core Processor"), DualCacheTopology()));
        var unknown = Compatibility.Check(compatibility, Pc(), topology: null);
        Assert.Contains(unknown, new[] { Strings.In(Strings.Portuguese, "compatibility.cacheTopologyUnknown"),
            Strings.In(Strings.English, "compatibility.cacheTopologyUnknown") });
    }

    [Fact]
    public void LaptopFailsDesktopRequirement() => Assert.NotNull(Check(Pc(laptop: true), "desktop"));

    [Theory]
    [InlineData("NVIDIA GeForce RTX 4070", true)]
    [InlineData("NVIDIA GeForce RTX 3060 Ti", true)]
    [InlineData("NVIDIA GeForce RTX 5090", true)]
    [InlineData("NVIDIA GeForce RTX 4060 Laptop GPU", true)]
    [InlineData("NVIDIA GeForce RTX 2080 SUPER", false)]
    [InlineData("NVIDIA GeForce GTX 1660 SUPER", false)]
    [InlineData("NVIDIA GeForce GTX 1060 6GB", false)]
    [InlineData("NVIDIA GeForce GTX 960", false)]
    [InlineData("AMD Radeon RX 7800 XT", true)]
    [InlineData("AMD Radeon RX 9070 XT", true)]
    [InlineData("AMD Radeon RX 6600", true)]
    [InlineData("AMD Radeon RX 5700 XT", false)]
    [InlineData("AMD Radeon RX 580", false)]
    [InlineData("AMD Radeon(TM) Graphics", false)]
    [InlineData("Intel(R) Arc(TM) B580 Graphics", true)]
    public void HagsSupport(string gpu, bool supported) => Assert.Equal(supported, Check(Pc(gpus: gpu), "gpu-hags") is null);

    [Fact]
    public void HagsTweakSkipsGtxAndReachesRtx()
    {
        var hags = TweakCatalog.LoadEmbedded().Single(tweak => tweak.Id == "hags-on");
        Assert.Contains("gpu-hags", hags.Compat.Hardware);
        Assert.Contains("HAGS", Compatibility.Check(hags.Compat, Pc(gpus: "NVIDIA GeForce GTX 1080 Ti")));
        Assert.Null(Compatibility.Check(hags.Compat, Pc(gpus: "NVIDIA GeForce RTX 3070")));
        // A GTX next to an integrated GPU still does not qualify.
        Assert.NotNull(Compatibility.Check(hags.Compat, Pc(gpus: ["NVIDIA GeForce GTX 1650", "AMD Radeon(TM) Graphics"])));
    }

    [Fact]
    public void VanguardWarningAppearsOnlyWhenValorantIsInstalled()
    {
        var vbs = TweakCatalog.LoadEmbedded().Single(tweak => tweak.Id == "vbs-off");
        var games = DataCatalog.Games();
        var valorant = games.Single(game => game.Id == "valorant");
        var cs2 = games.Single(game => game.Id == "cs2");

        var warning = Compatibility.AntiCheatWarning(vbs.Compat, [cs2, valorant]);
        Assert.NotNull(warning);
        Assert.Contains("VALORANT (Vanguard)", warning);
        Assert.DoesNotContain("Counter-Strike", warning);
        Assert.Null(Compatibility.AntiCheatWarning(vbs.Compat, [cs2]));
        Assert.Null(Compatibility.AntiCheatWarning(new TweakCompatibility([], []), [valorant]));
    }

    [Fact]
    public void AntiCheatNamesMatchCombinedEntries()
    {
        var fortnite = DataCatalog.Games().Single(game => game.Id == "fortnite"); // "Easy Anti-Cheat / BattlEye"
        Assert.Contains("BattlEye", Compatibility.AntiCheatWarning(new TweakCompatibility([], ["BattlEye"]), [fortnite]));
    }

    [Fact]
    public void UnknownTokenIsNeverSatisfied() => Assert.Contains("desconhecido", Check(Pc(), "warp-drive"));

    [Fact]
    public void XboxServicesAreNeverTouchedOnDualCcdX3d()
    {
        var xbox = TweakCatalog.LoadEmbedded().Single(tweak => tweak.Id == "xbox-services-manual");
        Assert.Equal(TweakLevel.Extreme, xbox.Level);
        Assert.NotNull(Compatibility.Check(xbox.Compat, Pc("AMD Ryzen 9 7950X3D 16-Core Processor"), DualCacheTopology()));
        Assert.Null(Compatibility.Check(xbox.Compat, Pc("AMD Ryzen 7 7800X3D 8-Core Processor"), HomogeneousTopology()));
    }

    [Theory]
    [InlineData(16, false)]
    [InlineData(31, true)]
    [InlineData(64, true)]
    public void Ram32GbToken(int gb, bool allowed)
    {
        var pc = Pc() with { Memory = new MemoryInfo((long)gb << 30, 0, []) };
        Assert.Equal(allowed, Check(pc, "ram-32gb") is null);
        Assert.NotNull(Check(Pc(), "ram-32gb"));
    }

    [Theory]
    [InlineData("Microsoft Windows 11 Home Single Language", false)]
    [InlineData("Microsoft Windows 11 Pro", true)]
    [InlineData("Microsoft Windows 11 Enterprise", true)]
    public void NotHomeToken(string caption, bool allowed) =>
        Assert.Equal(allowed, Check(Pc() with { Os = Pc().Os with { Caption = caption } }, "not-home") is null);

    [Fact]
    public void CompatibilityCheckBlocksAWindows11OnlyTweakOnWindows10BeforeHardware()
    {
        var pc = Pc();
        var windows10 = pc with { Os = pc.Os with { Build = "19045" } };
        var compat = new TweakCompatibility([], [], new OsCompatibility(["win11"], 22000));
        Assert.Equal(Strings.T("compatibility.osWindows11Only"), Compatibility.Check(compat, windows10));
        Assert.Null(Compatibility.Check(compat, pc with { Os = pc.Os with { Build = "26100" } }));
        Assert.True(new TweakCompatibility([], [], new OsCompatibility(["win10", "win11"])).IsUnrestricted);
        Assert.False(compat.IsUnrestricted);
    }
}
