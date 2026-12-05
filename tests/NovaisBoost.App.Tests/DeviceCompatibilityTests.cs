using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class DeviceCompatibilityTests
{
    private static CpuTopology UniformTopology => new([], new Dictionary<byte, long> { [0] = 32L << 20 });

    [Fact]
    public void AudioTweakHiddenWithoutWriteAccess()
    {
        Assert.Null(DeviceTweaks.BuildAudioEnhancements(["denied"], _ => throw new UnauthorizedAccessException()));
        var tweak = DeviceTweaks.BuildAudioEnhancements(["denied", "available"], endpoint =>
            endpoint == "available" ? true : throw new System.Security.SecurityException());
        var action = Assert.IsType<RegistryAction>(Assert.Single(tweak!.Actions));
        Assert.EndsWith(@"\available\FxProperties", action.Path);
    }

    [Fact]
    public void QosBuilderHandlesNoGamesAndCreatesOnePolicyPerExecutable()
    {
        Assert.Null(DeviceTweaks.BuildQos([]));

        var games = DataCatalog.Games().ToDictionary(game => game.Id);
        var tweaks = DeviceTweaks.BuildQos([
            new InstalledGame(games["cs2"], @"C:\\Games\\cs2.exe"),
            new InstalledGame(games["cs2"], @"C:\\Other\\CS2.EXE"),
            new InstalledGame(games["apex"], @"C:\\Games\\r5apex.exe")]);

        Assert.Equal("games-qos", tweaks!.Id);
        var actions = tweaks.Actions.Cast<RegistryAction>().ToArray();
        Assert.Equal(23, actions.Length);
        Assert.Contains(actions, action => action.Path.EndsWith("NOVAIS boost cs2", StringComparison.Ordinal));
        Assert.Contains(actions, action => action.Path.EndsWith("NOVAIS boost r5apex", StringComparison.Ordinal));
        Assert.All(actions, action => Assert.Equal(RegistryOperation.Set, action.Operation));
    }

    [Fact]
    public void DisplayAudioBuilderIncludesOnlyNamedDevicesWithAnIdentifier()
    {
        var tweaks = DeviceTweaks.BuildDisplayAudio([
            ("PCI\\GPU0", "NVIDIA High Definition Audio"),
            ("PCI\\GPU1", "AMD High Definition Audio"),
            ("PCI\\GPU2", "Intel(R) Display Audio"),
            ("USB\\HDMI", "HDMI audio"),
            ((string?)null, "DisplayPort Audio"),
            ("USB\\ANALOG", "USB analog audio")]);

        Assert.Equal(4, tweaks.Count);
        Assert.Equal(["display-audio-off-1", "display-audio-off-2", "display-audio-off-3", "display-audio-off-4"],
            tweaks.Select(tweak => tweak.Id));
        Assert.All(tweaks, tweak => Assert.Equal(TweakEvidence.Experimental, tweak.Evidence));
        Assert.All(tweaks, tweak => Assert.IsType<DeviceAction>(Assert.Single(tweak.Actions)));
    }

    [Fact]
    public void LaptopNeverGetsBatteryHostileTweaks()
    {
        var desktop = new HardwareSnapshot(DateTimeOffset.UnixEpoch, new OsInfo("Windows 11 Pro", "26200", "25H2", TimeSpan.Zero, false, false),
            null, [new GpuInfo("NVIDIA GeForce RTX 4070", null, null, null, null), new GpuInfo("AMD Radeon RX 9070", null, null, null, null)],
            new MemoryInfo(32L << 30, 16L << 30, []),
            null, [], [], [], [], null, new SystemFlags(null, null, null, null), [], []);
        var catalog = TweakCatalog.LoadEmbedded().ToDictionary(tweak => tweak.Id);
        var game = new InstalledGame(DataCatalog.Games().First(game => game.Id == "cs2"), @"C:\Games\cs2.exe");
        var hostile = new[]
        {
            catalog["power-plan"], catalog["power-throttling-off"], catalog["timer-resolution"], catalog["nvidia-power-max"],
            catalog["memory-compression-off"], Debloat.HibernationTweak(null), AmdProfiles.Competitive(),
            DeviceTweaks.BuildNicTweak("nic-power", "Rede", "Rede", TweakLevel.Competitive, [], ["Ethernet"]),
            DeviceTweaks.BuildNicTweak("nic-interrupt-moderation", "Rede", "Rede", TweakLevel.Extreme, [], ["Ethernet"]),
            DeviceTweaks.GpuPreference([game], desktop)!, Assert.Single(NvidiaProfiles.Build([game], null))
        }.Concat(TweakCatalog.LoadDynamicTemplates());

        foreach (var tweak in hostile)
        {
            Assert.True(tweak.Compat.Hardware.Contains("desktop") || tweak.Compat.Hardware.Contains("laptop-ac-only"));
            Assert.Null(Compatibility.Check(tweak.Compat, desktop, UniformTopology));
            foreach (var onBattery in new[] { false, true })
            {
                var laptop = desktop with { Os = desktop.Os with { IsLaptop = true, OnBattery = onBattery } };
                if (tweak.Compat.Hardware.Contains("laptop-ac-only"))
                    Assert.Equal(onBattery ? "requer o notebook na tomada; não reduzimos a autonomia nem elevamos o calor na bateria" : null,
                        Compatibility.Check(tweak.Compat, laptop, UniformTopology));
                else
                    Assert.NotNull(Compatibility.Check(tweak.Compat, laptop, UniformTopology));
            }
        }
        Assert.Null(Compatibility.Check(catalog["game-mode"].Compat,
            desktop with { Os = desktop.Os with { IsLaptop = true, OnBattery = true } }, UniformTopology));
    }
}
