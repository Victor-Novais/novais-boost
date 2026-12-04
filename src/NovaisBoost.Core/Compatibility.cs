using System.Text.RegularExpressions;

namespace NovaisBoost.Core;

/// <summary>Hardware requirement tokens used in the "compat.hardware" field of a tweak.</summary>
public static partial class Compatibility
{
    public static string? Check(TweakCompatibility compat, HardwareSnapshot pc, CpuTopology? topology = null)
    {
        if (compat.Os is { } os && CheckOs(os, pc.Os.Build, pc.Os.Caption) is { } osReason)
            return osReason;
        foreach (var token in compat.Hardware)
        {
            var reason = token switch
            {
                "desktop" => pc.Os.FormFactor switch
                {
                    FormFactor.Desktop => null,
                    FormFactor.Laptop => "requer um desktop (em notebook afeta bateria e temperatura)",
                    _ => Strings.T("formFactor.desktopBlocked")
                },
                "laptop-ac-only" => NotebookRules.BatteryHostileReason(pc),
                "gpu-discrete" => pc.Gpus.Any(gpu => gpu.IsDiscrete) ? null : "requer uma GPU dedicada",
                "gpu-nvidia" => pc.Gpus.Any(gpu => gpu.IsDiscrete && gpu.Vendor == GpuVendor.Nvidia) ? null : "requer uma GPU NVIDIA",
                "gpu-amd" => pc.Gpus.Any(gpu => gpu.IsDiscrete && gpu.Vendor == GpuVendor.Amd) ? null : Strings.T("vendorGpu.requiresRadeon"),
                "gpu-hags" => pc.Gpus.Any(SupportsHags) ? null : Strings.T("compatibility.gpuHags"),
                "not-dual-ccd-x3d" => topology is { HasCacheSizeData: true } knownTopology
                    ? knownTopology.RequiresBalancedPowerPlan ? Strings.T("compatibility.cacheTopologyAsymmetric") : null
                    : Strings.T("compatibility.cacheTopologyUnknown"),
                "ram-32gb" => pc.Memory is { TotalBytes: >= MinBytesFor32Gb } ? null : "requer 32 GB de RAM ou mais",
                // Windows Update for Business policies (deferrals) are ignored by the Home edition.
                "not-home" => pc.Os.Caption.Contains("Home", StringComparison.OrdinalIgnoreCase) ? "não funciona no Windows Home (só Pro, Education e Enterprise)" : null,
                _ => $"requisito desconhecido \"{token}\""
            };
            if (reason is not null)
                return reason;
        }
        return null;
    }

    /// <summary>Null when the running Windows build matches "compat.os"; otherwise the reason (unknown builds are blocked).</summary>
    public static string? CheckOs(OsCompatibility os, string? build, string? caption = null)
    {
        if (!int.TryParse(build, out var number) || number <= 0)
            return Strings.T("compatibility.osUnknown");
        var family = WindowsSupport.Family(number);
        if (!os.Windows.Contains(family, StringComparer.Ordinal))
            return Strings.T(family == "win10" ? "compatibility.osWindows11Only" : "compatibility.osWindows10Only");
        if (os.MinBuild is { } minimum && number < minimum)
            return Strings.T("compatibility.osMinBuild", minimum, number);
        if (os.Editions is { } editions && (caption is null || !editions.Any(edition =>
            caption.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(edition, StringComparer.OrdinalIgnoreCase))))
            return Strings.T("compatibility.osEdition", string.Join(", ", editions));
        return null;
    }

    /// <summary>
    /// Null when no installed game uses an anti-cheat listed in "compat.antiCheat"; otherwise the warning to show at review.
    /// </summary>
    public static string? AntiCheatWarning(TweakCompatibility compat, IEnumerable<GameDefinition> installed)
    {
        var games = installed.DistinctBy(game => game.Id)
            .Select(game => (game.Name, AntiCheat: compat.AntiCheat.FirstOrDefault(name => game.AntiCheat.Contains(name, StringComparison.OrdinalIgnoreCase))))
            .Where(game => game.AntiCheat is not null).ToArray();
        if (games.Length == 0)
            return null;
        var list = string.Join(", ", games.Select(game => $"{game.Name} ({game.AntiCheat})"));
        return $"Jogo instalado com anti-cheat que pode recusar este ajuste: {list}. " +
            "Se o jogo pedir, desfaça o ajuste em Reverter / Backups.";
    }

    /// <summary>32 GB modules report a little less to Windows (reserved memory, integrated GPU), so 30 GiB counts as 32 GB.</summary>
    private const long MinBytesFor32Gb = 30L << 30;

    /// <summary>
    /// Hardware eligibility for the adjustment. The installed driver and Windows build still determine availability.
    /// </summary>
    public static bool SupportsHags(GpuInfo gpu) => gpu.IsDiscrete && (gpu.PciId is not null
        ? gpu.Classification?.Hags is true
        : gpu.Vendor switch
    {
        GpuVendor.Nvidia => NvidiaHags().IsMatch(gpu.Name),
        GpuVendor.Amd => AmdHags().IsMatch(gpu.Name),
        GpuVendor.Intel => gpu.Name.Contains("Arc", StringComparison.OrdinalIgnoreCase),
        _ => false
    });

    [GeneratedRegex(@"\bRTX\s?[3-9]0[5-9]0\b", RegexOptions.IgnoreCase)]
    private static partial Regex NvidiaHags();

    [GeneratedRegex(@"\bRX\s?[6-9]\d{3}\b", RegexOptions.IgnoreCase)]
    private static partial Regex AmdHags();
}
