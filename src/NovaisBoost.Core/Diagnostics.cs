using System.Globalization;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Core;

public enum Severity { Critical, Warning, Info }

public enum FindingCategory { Stability, Memory, Graphics, Storage, Display, Power, Windows, Network, Software }

/// <param name="Source">Where the data behind the finding comes from (WMI class, event log, registry...).</param>
public sealed record Finding(string Id, Severity Severity, string Title, string Detail, string Recommendation, string? Source = null)
{
    internal bool CorroboratingOnly { get; init; }
    public int Penalty => CorroboratingOnly ? 0 : Severity switch { Severity.Critical => 15, Severity.Warning => 7, _ => 2 };
    public FindingCategory Category => Diagnostics.CategoryOf(Id);
}

/// <param name="Categories">Points lost per category, already capped.</param>
public sealed record DiagnosticReport(int Score, IReadOnlyList<Finding> Findings)
{
    public HealthScoreDiff? Changes { get; init; }
    public IReadOnlyDictionary<FindingCategory, int> Categories { get; init; } = new Dictionary<FindingCategory, int>();
}

/// <summary>Pure rules over a hardware snapshot. No system access, fully testable.</summary>
public static class Diagnostics
{
    private const string CpuMitigationsRepair = "repair-cpu-mitigations";
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>
    /// Most points a category can take from the score (health score v2): ten disk warnings cannot zero the score,
    /// and stability problems weigh the most.
    /// </summary>
    public static readonly IReadOnlyDictionary<FindingCategory, int> CategoryCaps = new Dictionary<FindingCategory, int>
    {
        [FindingCategory.Stability] = 45, [FindingCategory.Memory] = 30, [FindingCategory.Graphics] = 30,
        [FindingCategory.Storage] = 25, [FindingCategory.Display] = 20, [FindingCategory.Power] = 20,
        [FindingCategory.Windows] = 15, [FindingCategory.Network] = 15, [FindingCategory.Software] = 10
    };

    /// <param name="user">What the user told about the PC (power supply); optional.</param>
    public static DiagnosticReport Evaluate(HardwareSnapshot pc, DateOnly today, PcSettings? user = null)
    {
        var findings = new List<Finding>();
        if (user is not null && PowerSupply.Evaluate(pc, user) is { } psu)
            findings.Add(psu);
        Memory(pc, findings);
        Storage(pc, findings);
        Graphics(pc, today, findings);
        Displays(pc, findings);
        Power(pc, findings);
        Windows(pc, today, findings);
        Network(pc, findings);
        Stability(pc, findings);
        Software(pc, findings);
        DeviceRules.Evaluate(pc, findings);
        F36Diagnostics.Evaluate(pc, ExistingMetrics.Hardware(pc, "unknown").ToArray(), findings);

        var ordered = findings.OrderBy(finding => finding.Severity).ThenBy(finding => finding.Id, StringComparer.Ordinal).ToArray();
        var lost = ordered.Where(finding => finding.Penalty > 0).GroupBy(finding => finding.Category)
            .ToDictionary(group => group.Key, group => Math.Min(CategoryCaps[group.Key], group.Sum(finding => finding.Penalty)));
        return new DiagnosticReport(Math.Clamp(100 - lost.Values.Sum(), 0, 100), ordered) { Categories = lost };
    }

    public static FindingCategory CategoryOf(string id) => id switch
    {
        "whea-fatal" or "whea-corrected" or "crashes" or "psu-undersized" or "gpu-tdr" or "microcode-outdated" or "microcode-update" => FindingCategory.Stability,
        "memory-unreadable" or "memory-pressure" or "memory-slow" or "wsl-vm" or "nonpaged-pool" or "single-channel" or "ram-same-channel" or "xmp-expo" or "xmp-expo-likely" => FindingCategory.Memory,
        "hybrid-gpu" or "mux-integrated" or "resizable-bar" or "hags" or "gpu-thermal" or "gpu-power-limit" or "gpu-power-headroom" or "vram-over-budget" => FindingCategory.Graphics,
        "ram-rank-mixed" or "page-faults-high" or "hard-faults-high" => FindingCategory.Memory,
        "nvme-link-reduced" or "storage-driver-missing" or "disk-queue-high" => FindingCategory.Storage,
        "e-core-bound" or "cstate-latency" => FindingCategory.Power,
        _ when id.StartsWith("gpu-", StringComparison.Ordinal) => FindingCategory.Graphics,
        "refresh-rate" or "display-hdmi" or "vrr-off" => FindingCategory.Display,
        "on-battery" or "battery-wear" or "thermal-throttling" or "power-plan" or "custom-power-plan" or "cpu-throttling" or "cpu-below-base" => FindingCategory.Power,
        "wifi" or "link-speed" or "nic-rss-off" or "nic-buffers" => FindingCategory.Network,
        "overlays" or "other-optimizers" or "third-party-antivirus" => FindingCategory.Software,
        _ when id.StartsWith("disk-", StringComparison.Ordinal) || id is "system-disk-space" or "system-hdd" or "game-on-hdd" or "trim-off"
            or "pagefile-off" or "pagefile-hdd" => FindingCategory.Storage,
        _ => FindingCategory.Windows
    };

    private static void Memory(HardwareSnapshot pc, List<Finding> findings)
    {
        if (pc.Memory?.Modules.Any(module => module.CanCheckProfile()) != true)
            findings.Add(new Finding("memory-unreadable", Severity.Warning, Strings.T("memory.unreadableTitle"),
                Strings.T("memory.unreadableDetail"), Strings.T("memory.unreadableAdvice"), "Win32_PhysicalMemory / SMBIOS 17"));
        if (pc.Memory is not { } memory)
            return;

        if (memory.UsedPercent is { } used && used >= 80)
        {
            var top = string.Join(", ", pc.TopProcesses.Take(3).Select(process => $"{process.Name} ({Gb(process.WorkingSetBytes)})"));
            findings.Add(new Finding("memory-pressure", used >= 90 ? Severity.Critical : Severity.Warning,
                global::NovaisBoost.Core.Strings.T("legacy.113d6cf01c570f0b", ((object?)(used) ?? string.Empty)),
                top.Length > 0 ? $"Maiores consumidores: {top}." : global::NovaisBoost.Core.Strings.T("legacy.57790f5280592be7"),
                global::NovaisBoost.Core.Strings.T("legacy.400e709b20065a73")));
        }

        var vm = pc.TopProcesses.Where(process => process.Name.StartsWith("vmmem", StringComparison.OrdinalIgnoreCase))
            .MaxBy(process => process.WorkingSetBytes);
        if (vm is { WorkingSetBytes: >= 4 * 1_073_741_824L })
            findings.Add(new Finding("wsl-vm", Severity.Warning,
                global::NovaisBoost.Core.Strings.T("legacy.a4c7066c6e627edb", ((object?)(Gb(vm.WorkingSetBytes)) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.c99909df6216d84a"),
                global::NovaisBoost.Core.Strings.T("legacy.d9431cf499fc1ff5")));

        if (memory.NonPagedPoolBytes > 2 * 1_073_741_824L)
            findings.Add(new Finding("nonpaged-pool", Severity.Info,
                global::NovaisBoost.Core.Strings.T("legacy.072f69c48c259f0f", ((object?)(Gb(memory.NonPagedPoolBytes)) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.d3106bc8273d884d"),
                global::NovaisBoost.Core.Strings.T("legacy.7748114baa90ad93")));

        if (memory.Modules.Count == 1)
            findings.Add(new Finding("single-channel", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.12a3d88c43398173"),
                global::NovaisBoost.Core.Strings.T("legacy.3d9adeff67205c49"),
                global::NovaisBoost.Core.Strings.T("legacy.20f79ccfbd71ca48")));
        else if (memory.Modules.Count >= 2)
        {
            var patterns = DataCatalog.MemorySlots();
            var channels = memory.Modules.Select(module => KnownSoftware.ChannelOf(module, pc.Board?.Manufacturer, patterns)).ToArray();
            if (channels.All(channel => channel is not null) && channels.Distinct().Count() == 1)
                findings.Add(new Finding("ram-same-channel", Severity.Warning,
                    global::NovaisBoost.Core.Strings.T("legacy.cb887490304cfe54", ((object?)(channels[0]) ?? string.Empty), ((object?)(string.Join(", ", memory.Modules.Select(module => module.Slot))) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.e6dadedcbdae4806"),
                    global::NovaisBoost.Core.Strings.T("legacy.7e3adf3c69bf530d"),
                    $"{memory.ModuleSource ?? "Win32_PhysicalMemory"} + data/memory-slots.json"));
        }

        var slow = memory.Modules.FirstOrDefault(module => module.RatedMts > 0 && module.ConfiguredMts > 0 && module.ConfiguredMts < module.RatedMts - 100);
        if (slow is not null)
        {
            findings.Add(new Finding("xmp-expo", Severity.Critical,
                global::NovaisBoost.Core.Strings.T("legacy.cad2157525e5e6a2", ((object?)(slow.ConfiguredMts) ?? string.Empty), ((object?)(slow.RatedMts) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.ab04dd51a5973d01"),
                global::NovaisBoost.Core.Strings.T("legacy.2790fc207b839299"), memory.ModuleSource));
            return;
        }

        var baseline = memory.Modules.FirstOrDefault(module =>
            module.Kind == MemoryKind.Ddr5 && module.ConfiguredMts is > 0 and <= 4800 ||
            module.Kind == MemoryKind.Ddr4 && module.ConfiguredMts is > 0 and <= 2666);
        if (baseline is not null)
            findings.Add(new Finding("xmp-expo-likely", Severity.Warning,
                global::NovaisBoost.Core.Strings.T("legacy.edc6b863715b3958", ((object?)(Kind(baseline.Kind)) ?? string.Empty), ((object?)(baseline.ConfiguredMts) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.c32a5c043f6ffee0"),
                global::NovaisBoost.Core.Strings.T("legacy.b77f79fc22e7179a", ((object?)((baseline.PartNumber is { Length: > 0 } part ? $" ({part.Trim()})" : "")) ?? string.Empty)), memory.ModuleSource));
    }

    private static void Storage(HardwareSnapshot pc, List<Finding> findings)
    {
        foreach (var volume in pc.Volumes)
        {
            var free = volume.FreePercent;
            if (volume.IsSystem && free < 15)
                findings.Add(new Finding("system-disk-space", free < 10 ? Severity.Critical : Severity.Warning,
                    global::NovaisBoost.Core.Strings.T("legacy.c9c1eee66e54ac90", ((object?)(volume.Letter) ?? string.Empty), ((object?)(free) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.932435a0ca9a49c8", ((object?)(Gb(volume.FreeBytes)) ?? string.Empty), ((object?)(Gb(volume.TotalBytes)) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.d059ffb36c4945ba")));
            else if (!volume.IsSystem && free < 10)
                findings.Add(new Finding($"disk-space-{volume.Letter?.TrimEnd(':').ToLowerInvariant() ?? string.Empty}", Severity.Info,
                    global::NovaisBoost.Core.Strings.T("legacy.d62671bffb710e79", ((object?)(volume.Letter) ?? string.Empty), ((object?)(free) ?? string.Empty)), global::NovaisBoost.Core.Strings.T("legacy.ab0398ff37f424a1", ((object?)(Gb(volume.FreeBytes)) ?? string.Empty), ((object?)(Gb(volume.TotalBytes)) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.6fa952c1923b1ed3")));
        }

        foreach (var disk in pc.Disks.Where(disk => disk.Health is DiskHealth.Warning or DiskHealth.Unhealthy))
            findings.Add(new Finding("disk-health", Severity.Critical, global::NovaisBoost.Core.Strings.T("legacy.9b6e4f7e361cd372", ((object?)(disk.Name) ?? string.Empty)),
                "O Windows reporta falhas neste disco.", global::NovaisBoost.Core.Strings.T("legacy.410c36f901ee93ba")));

        if (pc.Disks.Any(disk => disk.IsSystem && disk.Media == DiskMedia.Hdd))
            findings.Add(new Finding("system-hdd", Severity.Critical, global::NovaisBoost.Core.Strings.T("legacy.8a599a55fd92e281"),
                global::NovaisBoost.Core.Strings.T("legacy.a70809d06c5e28b5"), global::NovaisBoost.Core.Strings.T("legacy.913eff9ffa917448")));

        if (pc.Deep is not { } deep)
            return;
        var hasSsd = pc.Disks.Any(disk => disk.Media == DiskMedia.Ssd);
        var onHdd = (deep.Games ?? []).Where(game => game.Media == DiskMedia.Hdd).Select(game => game.Name).Distinct().ToArray();
        if (onHdd.Length > 0)
            findings.Add(new Finding("game-on-hdd", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.f8dc95196c35f0d1", ((object?)(string.Join(", ", onHdd)) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.62683af82288a200"),
                hasSsd ? global::NovaisBoost.Core.Strings.T("legacy.565c0632a1afbd7e")
                    : global::NovaisBoost.Core.Strings.T("legacy.a66014dde6946b70"),
                global::NovaisBoost.Core.Strings.T("legacy.67f3c7554a4d1a1d")));

        if (deep.TrimEnabled == false && hasSsd)
            findings.Add(new Finding("trim-off", Severity.Critical, global::NovaisBoost.Core.Strings.T("legacy.18c5f98858a8341d"),
                global::NovaisBoost.Core.Strings.T("legacy.43aa61543fea76f7"),
                global::NovaisBoost.Core.Strings.T("legacy.ad917a7d2d6a4352"),
                "fsutil behavior query DisableDeleteNotify"));

        if (deep.Pagefile is { } pagefile)
        {
            if (!pagefile.Automatic && pagefile.Files.Count == 0)
                findings.Add(new Finding("pagefile-off", Severity.Critical, global::NovaisBoost.Core.Strings.T("legacy.5ded3a7b9463f7c6"),
                    global::NovaisBoost.Core.Strings.T("legacy.37a752381ee5d02c"),
                    global::NovaisBoost.Core.Strings.T("legacy.259db485cf3d0eb1"),
                    "Win32_ComputerSystem.AutomaticManagedPagefile, Win32_PageFileUsage"));
            var hddFiles = pagefile.Files.Where(file => VolumeOf(pc, file.Path)?.Media == DiskMedia.Hdd).ToArray();
            if (hddFiles.Length > 0 && hasSsd)
                findings.Add(new Finding("pagefile-hdd", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.601a44f18c80d8d3", ((object?)(hddFiles[0].Path) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.56185270f1e2da7b"),
                    global::NovaisBoost.Core.Strings.T("legacy.2bee406479aec915"),
                    "Win32_PageFileUsage + MSFT_PhysicalDisk.MediaType"));
        }
    }

    private static VolumeInfo? VolumeOf(HardwareSnapshot pc, string path) => pc.Volumes.FirstOrDefault(volume =>
        path.StartsWith(volume.Letter, StringComparison.OrdinalIgnoreCase));

    private static void Graphics(HardwareSnapshot pc, DateOnly today, List<Finding> findings)
    {
        var discrete = pc.Gpus.Where(gpu => gpu.IsDiscrete).ToArray();
        if (discrete.Length > 0 && pc.Gpus.Any(gpu => gpu.IsIntegrated))
            findings.Add(new Finding("hybrid-gpu", Severity.Info,
                global::NovaisBoost.Core.Strings.T("legacy.240e91ea30342208", ((object?)(discrete[0].Name) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.77f75478fdb814f4"),
                global::NovaisBoost.Core.Strings.T("legacy.69432914d83fffcb")));
        if (pc.Deep?.Notebook?.Graphics is { IsHybrid: true } graphics && graphics.InternalDisplay == InternalDisplayPath.Integrated)
            findings.Add(new Finding("mux-integrated", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.57c84ceb7291e869"),
                NotebookRules.GraphicsAdvice(graphics),
                global::NovaisBoost.Core.Strings.T("legacy.88c427235e3f8c39"), graphics.Source));

        foreach (var gpu in discrete)
        {
            if (gpu.DriverDate is { } date && today.DayNumber - date.DayNumber > 180)
                findings.Add(new Finding("gpu-driver-age", Severity.Warning,
                    global::NovaisBoost.Core.Strings.T("legacy.e984b869e31d690b", ((object?)(date.ToString("dd/MM/yyyy", PtBr)) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.eea5f8b346bff707", ((object?)(gpu.Name) ?? string.Empty), ((object?)(gpu.DriverVersion ?? "?") ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.f6c08a902ec7af01")));
            if (gpu.ResizableBar == false)
                findings.Add(new Finding("resizable-bar", Severity.Warning, "Resizable BAR desligado",
                    global::NovaisBoost.Core.Strings.T("legacy.2512dab55d18ff0f", ((object?)(gpu.Name) ?? string.Empty)), global::NovaisBoost.Core.Strings.T("legacy.79f906d69aa845f7")));
        }

        foreach (var gpu in discrete)
        {
            if (gpu.IsDiscrete && gpu.Pcie is { } link && link.CurrentWidth > 0 && link.CurrentWidth < link.MaxWidth)
                findings.Add(new Finding("gpu-pcie-width", pc.Os.IsLaptop ? Severity.Info : Severity.Critical,
                    global::NovaisBoost.Core.Strings.T("legacy.5f3b6a7627ce8c4c", ((object?)(link.CurrentWidth) ?? string.Empty), ((object?)(link.MaxWidth) ?? string.Empty)),
                    pc.Os.IsLaptop
                        ? global::NovaisBoost.Core.Strings.T("legacy.11c5cb7b3d6b820c", ((object?)(gpu.Name) ?? string.Empty))
                        : global::NovaisBoost.Core.Strings.T("legacy.2062e8000815504b", ((object?)(gpu.Name) ?? string.Empty)),
                    pc.Os.IsLaptop ? global::NovaisBoost.Core.Strings.T("legacy.8d1eb15b0631527d")
                        : global::NovaisBoost.Core.Strings.T("legacy.811795a92c2ed49a"),
                    "Win32_PnPEntity DEVPKEY_PciDevice_CurrentLinkWidth/MaxLinkWidth"));
            else if (gpu.IsDiscrete && gpu.Pcie is { } speed && speed.CurrentGeneration > 0 && speed.CurrentGeneration < speed.MaxGeneration)
                findings.Add(new Finding("gpu-pcie-gen", Severity.Info,
                    global::NovaisBoost.Core.Strings.T("legacy.9f292335b63c8582", ((object?)(speed.CurrentGeneration) ?? string.Empty), ((object?)(speed.MaxGeneration) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.dc48991d3361cac9"),
                    global::NovaisBoost.Core.Strings.T("legacy.e9e8bcd008fb0717"),
                    "Win32_PnPEntity DEVPKEY_PciDevice_CurrentLinkSpeed/MaxLinkSpeed"));

            if (gpu.Sensors is { } sensors)
            {
                if (sensors.ThermalLimited || sensors.TemperatureC >= 90)
                    findings.Add(new Finding("gpu-thermal", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.d9fc019bcdf3e1f9", ((object?)(sensors.TemperatureC) ?? string.Empty)),
                        global::NovaisBoost.Core.Strings.T("legacy.f5aa437bd928f4ad", ((object?)(gpu.Name) ?? string.Empty)),
                        global::NovaisBoost.Core.Strings.T("legacy.11fb3e2a78245b53"),
                        "NVML: nvmlDeviceGetTemperature, nvmlDeviceGetCurrentClocksEventReasons"));
                else if (sensors.PowerLimited && sensors.UtilizationPercent >= 80)
                    findings.Add(new Finding("gpu-power-limit", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.e4e45106240b455d"),
                        global::NovaisBoost.Core.Strings.T("legacy.1ab5bcb96aac1c90", ((object?)(gpu.Name) ?? string.Empty), ((object?)(sensors.UtilizationPercent) ?? string.Empty)),
                        global::NovaisBoost.Core.Strings.T("legacy.a98d06630817866a"),
                        "NVML: nvmlDeviceGetUtilizationRates, nvmlDeviceGetCurrentClocksEventReasons"));
            }
        }

        if (discrete.Any(Compatibility.SupportsHags) && pc.Flags.HardwareGpuScheduling == false)
            findings.Add(new Finding("hags", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.e5387fca6a5325cb"),
                global::NovaisBoost.Core.Strings.T("legacy.899f0bcc312c3473"),
                global::NovaisBoost.Core.Strings.T("legacy.e6275cdc39ac9c93")));
    }

    private static void Displays(HardwareSnapshot pc, List<Finding> findings)
    {
        foreach (var display in pc.Displays.Where(display => display.CurrentHz > 1 && display.MaxHz >= display.CurrentHz + 10))
            findings.Add(new Finding("refresh-rate", Severity.Critical,
                global::NovaisBoost.Core.Strings.T("legacy.507c39a9c76a8ed8", ((object?)(display.CurrentHz) ?? string.Empty), ((object?)(display.MaxHz) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.881fd126ba44cd36", ((object?)(display.Name) ?? string.Empty), ((object?)(display.Width) ?? string.Empty), ((object?)(display.Height) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.9656a7cc39488222", ((object?)(display.MaxHz) ?? string.Empty))));

        foreach (var display in pc.Displays.Where(display => display.Connection == DisplayConnection.Hdmi && display.MaxHz is > 1 and <= 120))
            findings.Add(new Finding("display-hdmi", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.46c569f0bee960f9", ((object?)(display.MaxHz) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.df0bcc09f62ff742", ((object?)(display.Name) ?? string.Empty), ((object?)(display.Width) ?? string.Empty), ((object?)(display.Height) ?? string.Empty), ((object?)(display.MaxHz) ?? string.Empty)) +
                global::NovaisBoost.Core.Strings.T("legacy.7141768ea074361e"),
                global::NovaisBoost.Core.Strings.T("legacy.4ca145799f842703"),
                "QueryDisplayConfig (outputTechnology), EnumDisplaySettings"));

        if (pc.Deep?.WindowedVrr == false)
            findings.Add(new Finding("vrr-off", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.fdd1c2fad46402fe"),
                global::NovaisBoost.Core.Strings.T("legacy.02558433f085d1d4"),
                global::NovaisBoost.Core.Strings.T("legacy.c05ec9c3b7d6cf36"),
                @"HKCU\Software\Microsoft\DirectX\UserGpuPreferences [DirectXUserGlobalSettings]"));
    }

    private static void Power(HardwareSnapshot pc, List<Finding> findings)
    {
        if (pc.Os.IsLaptop && pc.Os.OnBattery)
            findings.Add(new Finding("on-battery", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.45039ca1d52e2009"),
                global::NovaisBoost.Core.Strings.T("legacy.da0cc560991ceb13"), global::NovaisBoost.Core.Strings.T("legacy.7518c9d2d4faed9b")));

        if (pc.Deep?.Notebook?.Battery is { WearPercent: >= 30 } battery)
            findings.Add(new Finding("battery-wear", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.92ee96134918fe4f", ((object?)(battery.WearPercent) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.8309345f5ad62461", ((object?)(battery.FullChargeCapacityMwh) ?? string.Empty), ((object?)(battery.DesignCapacityMwh) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.f7e250c8485afd45"), "Win32_Battery"));
        if (pc.Deep?.Notebook?.Thermal is { TemperatureC: >= 85 } thermal)
            findings.Add(new Finding("thermal-throttling", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.8e5d05e99f0216b0", ((object?)(thermal.TemperatureC) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.5088dbdc0a8e58ce"),
                global::NovaisBoost.Core.Strings.T("legacy.50c3921aa87d342d"), thermal.Source));

        if (pc.PowerPlan is not { } plan)
            return;
        if (plan.Id == PowerPlanInfo.PowerSaver)
            findings.Add(new Finding("power-plan", Severity.Critical, global::NovaisBoost.Core.Strings.T("legacy.e21a66bbca02f6c2"),
                global::NovaisBoost.Core.Strings.T("legacy.615ac7227dd70f2f"), global::NovaisBoost.Core.Strings.T("legacy.0d956d794f2af5fa")));
        else if (plan.Id == PowerPlanInfo.Balanced)
            findings.Add(new Finding("power-plan", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.69a6a24d233957ea", ((object?)(plan.Name) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.adebc01a633c2191"), global::NovaisBoost.Core.Strings.T("legacy.46d1ec79ae6a5efa")));
        else if (!plan.IsWindowsDefault)
            findings.Add(new Finding("custom-power-plan", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.1935f2b2b811d650", ((object?)(plan.Name) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.6942f8dcfb9e6e55"),
                global::NovaisBoost.Core.Strings.T("legacy.bc70c386960a32fa")));
    }

    private static void Windows(HardwareSnapshot pc, DateOnly today, List<Finding> findings)
    {
        if (pc.Flags.GameMode == false)
            findings.Add(new Finding("game-mode", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.bb17a61da1bab2b2"),
                global::NovaisBoost.Core.Strings.T("legacy.4c0f94855a40ecce"), global::NovaisBoost.Core.Strings.T("legacy.c3e5ad2ed0dbe517")));
        if (pc.Flags.FastStartup == true)
            findings.Add(new Finding("fast-startup", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.1e0e6be9e194d5e4"),
                global::NovaisBoost.Core.Strings.T("legacy.c7464c989d4c2a80"), global::NovaisBoost.Core.Strings.T("legacy.2e28b18411a8e628")));
        if (pc.Flags.MemoryIntegrity == true)
            findings.Add(new Finding("memory-integrity", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.9867c6940a06f392"),
                global::NovaisBoost.Core.Strings.T("legacy.548d62a1c0c7a85f"), global::NovaisBoost.Core.Strings.T("legacy.7670b97204b5ab0c")));
        if (pc.Os.Uptime > TimeSpan.FromDays(7))
            findings.Add(new Finding("uptime", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.e96dc67866b4e24d", ((object?)(pc.Os.Uptime.Days) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.6ef303720d4cf740"), global::NovaisBoost.Core.Strings.T("legacy.2ad4e38ec360e93b")));
        if (pc.Board?.BiosDate is { } bios && today.DayNumber - bios.DayNumber > 730)
            findings.Add(new Finding("bios-age", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.c6e64cd4c09286bd", ((object?)(bios.ToString("MM/yyyy", PtBr)) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.7baa03968937c47a", ((object?)(pc.Board.Manufacturer) ?? string.Empty), ((object?)(pc.Board.Product) ?? string.Empty), ((object?)(pc.Board.BiosVersion) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.41abfed1fa7ed995")));
    }

    private static void Network(HardwareSnapshot pc, List<Finding> findings)
    {
        var connected = pc.Networks.Where(network => network.Connected).ToArray();
        if (connected.Length > 0 && connected.All(network => !network.Wired))
            findings.Add(new Finding("wifi", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.2ed70bff2e7e209f"),
                global::NovaisBoost.Core.Strings.T("legacy.4cb1ec7fff27da94"), global::NovaisBoost.Core.Strings.T("legacy.903a6105f2ce2f1c")));
        foreach (var wired in connected.Where(network => network.Wired && network.LinkBitsPerSecond is > 0 and < 1_000_000_000))
            findings.Add(new Finding("link-speed", Severity.Info, $"Rede cabeada a {wired.LinkBitsPerSecond / 1_000_000} Mbps",
                global::NovaisBoost.Core.Strings.T("legacy.301a4b0e6d41f1ea", ((object?)(wired.Name) ?? string.Empty)), global::NovaisBoost.Core.Strings.T("legacy.ef4219eb6b7af68c")));
    }

    private static void Stability(HardwareSnapshot pc, List<Finding> findings)
    {
        if (pc.Deep is not { } deep)
            return;

        if (deep.Events is { } events)
        {
            var source = global::NovaisBoost.Core.Strings.T("legacy.236aae8deedcc256");
            if (events.WheaFatal > 0)
                findings.Add(new Finding("whea-fatal", Severity.Critical, global::NovaisBoost.Core.Strings.T("legacy.05f930d79e03e990", ((object?)(events.Days) ?? string.Empty), ((object?)(events.WheaFatal) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.f9ed449b0eb3e76c"),
                    global::NovaisBoost.Core.Strings.T("legacy.abd5c43eb4f0ae67"), source));
            else if (events.WheaCorrected > 0)
                findings.Add(new Finding("whea-corrected", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.a0770903a74477de", ((object?)(events.Days) ?? string.Empty), ((object?)(events.WheaCorrected) ?? string.Empty)),
                    "O hardware se recuperou sozinho, mas erros corrigidos frequentes avisam instabilidade (RAM, CPU, PCIe ou riser).",
                    global::NovaisBoost.Core.Strings.T("legacy.6a363767f1ef3bb8"), source));

            var blueScreens = Math.Max(events.BugChecks, events.Minidumps ?? 0);
            var incidents = Math.Max(events.UnexpectedShutdowns, blueScreens);
            if (incidents > 0)
                findings.Add(new Finding("crashes", incidents > 2 ? Severity.Critical : Severity.Warning,
                    global::NovaisBoost.Core.Strings.T("legacy.c810fc2498b9c3ab", ((object?)(incidents) ?? string.Empty), ((object?)(events.Days) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.9746baf5a9d07cab", ((object?)(blueScreens) ?? string.Empty), ((object?)(events.UnexpectedShutdowns) ?? string.Empty)) +
                    global::NovaisBoost.Core.Strings.T("legacy.05d2d34e44558bb5"),
                    global::NovaisBoost.Core.Strings.T("legacy.933adcc1bc0a5d12"), source));

            var resets = events.DisplayResets + events.NvidiaDriverErrors;
            if (resets > 0)
                findings.Add(new Finding("gpu-tdr", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.ede8899abdcc7e25", ((object?)(resets) ?? string.Empty), ((object?)(events.Days) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.35eb87b694e9d8b6"),
                    global::NovaisBoost.Core.Strings.T("legacy.ef437054c6b94f45"), source));
        }

        if (deep.MicrocodeRevision is { } revision && pc.Cpu is { } cpu && cpu.Manufacturer.Contains("Intel", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var requirement in DataCatalog.Microcode().Where(item => item.Matches(cpu.Name)))
            {
                if (revision >= requirement.RecommendedRevision)
                    continue;
                var outdated = revision < requirement.MinimumRevision;
                findings.Add(new Finding(outdated ? "microcode-outdated" : "microcode-update", outdated ? Severity.Critical : Severity.Warning,
                    global::NovaisBoost.Core.Strings.T("legacy.5154241116cc7441", ((object?)(revision) ?? string.Empty), ((object?)((outdated ? "mínimo" : "recomendado")) ?? string.Empty), ((object?)((outdated ? requirement.MinimumRevision : requirement.RecommendedRevision)) ?? string.Empty)),
                    $"{requirement.Name}. {requirement.Detail}",
                    global::NovaisBoost.Core.Strings.T("legacy.4bfd0edc19998e57", ((object?)(requirement.Recommended) ?? string.Empty)),
                    @"HKLM\HARDWARE\DESCRIPTION\System\CentralProcessor\0 [Update Revision] + data/microcode.json"));
            }
        }
    }

    private static void Software(HardwareSnapshot pc, List<Finding> findings)
    {
        if (pc.Flags.Antivirus is { } products && Antivirus.ThirdParty(products) is { Length: > 0 } thirdParty)
            findings.Add(new Finding("third-party-antivirus", Severity.Info, Strings.T("antivirus.title", string.Join(", ", thirdParty)),
                Strings.T("antivirus.detail"), Strings.T("antivirus.advice"), "SecurityCenter2 AntivirusProduct"));
        if (pc.Deep is not { } deep)
            return;
        if (deep.Overlays is { Count: >= 2 } overlays)
            findings.Add(new Finding("overlays", Severity.Info, $"{overlays.Count} overlays abertos ao mesmo tempo",
                global::NovaisBoost.Core.Strings.T("legacy.fa9531ff61677736", ((object?)(string.Join(", ", overlays)) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.b1c4abe33b879a26"),
                global::NovaisBoost.Core.Strings.T("legacy.de43c0f0472f8dac")));
        if (deep.OptimizerTraces is { Count: > 0 } traces)
        {
            var mitigationDisabled = traces.Any(IsCpuMitigationsRepair);
            if (mitigationDisabled)
                findings.Add(new Finding("cpu-mitigations-off", Severity.Warning, Strings.T("diagnostic.mitigationsTitle"),
                    Strings.T("diagnostic.mitigationsDetail"), Strings.T("diagnostic.mitigationsAdvice"),
                    "FeatureSettingsOverride + data/repairs/cpu-mitigations.json"));
            findings.Add(new Finding("other-optimizers", Severity.Info, Strings.T("optimizer.traces", OptimizerTraces.Describe(traces)),
                string.Join(" · ", traces.Select(trace => $"{trace.Detail} ({trace.Source})")), Strings.T("optimizer.review"),
                string.Join(" + ", traces.Select(trace => trace.Source).Distinct(StringComparer.Ordinal)))
            {
                CorroboratingOnly = mitigationDisabled && traces.All(IsCpuMitigationsRepair)
            });
        }
        else if (deep.Optimizers is { Count: > 0 } optimizers)
            findings.Add(new Finding("other-optimizers", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.53c5a29edb6d575b", ((object?)(string.Join(", ", optimizers)) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.d44f036060770f45"),
                global::NovaisBoost.Core.Strings.T("legacy.b70df43208bb917d"),
                "Programas instalados (Uninstall) e processos + data/optimizers.json"));
    }

    private static bool IsCpuMitigationsRepair(OptimizerTrace trace) =>
        trace is { Kind: OptimizerTraceKind.Repair, Source: CpuMitigationsRepair };

    private static string Kind(MemoryKind kind) => kind switch
    {
        MemoryKind.Ddr5 => "DDR5", MemoryKind.Ddr4 => "DDR4", MemoryKind.Ddr3 => "DDR3", _ => ""
    };

    public static string Gb(long bytes) => (bytes / 1_073_741_824d).ToString(bytes >= 10L * 1_073_741_824 ? "0" : "0.#", PtBr) + " GB";
}
