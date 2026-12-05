namespace NovaisBoost.Core;

public static class MsiModeRules
{
    /// <summary>Only an existing MSI key with no driver-defined value is eligible.</summary>
    public static string? TweakFor(bool keyExists, object? msiSupported, string? deviceClass, IEnumerable<string> compatibleIds)
    {
        if (!keyExists || msiSupported is not null)
            return null;
        return deviceClass?.ToUpperInvariant() switch
        {
            "DISPLAY" or "NET" => "msi-mode",
            "SCSIADAPTER" when compatibleIds.Any(id => id.Equals(@"PCI\CC_010802", StringComparison.OrdinalIgnoreCase) ||
                id.EndsWith("&CC_010802", StringComparison.OrdinalIgnoreCase)) => "msi-mode",
            "USB" or "HDC" => "msi-mode-other",
            _ => null
        };
    }
}

/// <summary>F19 diagnosis: disk reliability, network adapter tuning, interrupt affinity, USB layout, game storage.</summary>
public static class DeviceRules
{
    public static void Evaluate(HardwareSnapshot pc, List<Finding> findings)
    {
        if (pc.Deep is not { } deep)
            return;
        Disks(deep, findings);
        Nics(deep, findings);
        Affinity(deep, findings);
        Usb(deep, findings);
        Games(pc, deep, findings);
    }

    private const string ReliabilitySource = @"root\Microsoft\Windows\Storage: MSFT_StorageReliabilityCounter";

    private static void Disks(DeepInfo deep, List<Finding> findings)
    {
        foreach (var disk in deep.Reliability ?? [])
        {
            if (disk.Wear is >= 90)
                findings.Add(new("disk-wear", Severity.Critical, global::NovaisBoost.Core.Strings.T("legacy.46c941b474f50b43", ((object?)(disk.Name) ?? string.Empty), ((object?)(disk.Wear) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.563f4be964ba2263"),
                    global::NovaisBoost.Core.Strings.T("legacy.9d03ed357c29b6f2"), ReliabilitySource));
            else if (disk.Wear is >= 70)
                findings.Add(new("disk-wear", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.e5877183d18b3e94", ((object?)(disk.Wear) ?? string.Empty), ((object?)(disk.Name) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.9e3e2603fe7fe37c"), global::NovaisBoost.Core.Strings.T("legacy.236c4ab3db61ab18"), ReliabilitySource));
            if (disk.ReadErrorsUncorrected is > 0)
                findings.Add(new("disk-read-errors", Severity.Critical, global::NovaisBoost.Core.Strings.T("legacy.0a9e79c44a986b0d", ((object?)(disk.Name) ?? string.Empty), ((object?)(disk.ReadErrorsUncorrected) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.c161ec42532d87f4"), global::NovaisBoost.Core.Strings.T("legacy.dbabe32c006e9bbe"), ReliabilitySource));
            if (disk.TemperatureC is >= 70)
                findings.Add(new("disk-temperature", Severity.Warning, $"Disco quente: {disk.Name} a {disk.TemperatureC} °C",
                    global::NovaisBoost.Core.Strings.T("legacy.9bb8c931f8ed0f69"),
                    global::NovaisBoost.Core.Strings.T("legacy.801b5e55ffd14f15"), ReliabilitySource));
            if (disk.WriteCacheEnabled == false)
                findings.Add(new("disk-write-cache", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.3d54d628c692c165", ((object?)(disk.Name) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.1d3fd9adaed31d59"),
                    global::NovaisBoost.Core.Strings.T("legacy.f18e33a924965d8d"),
                    "IOCTL_DISK_GET_CACHE_INFORMATION"));
        }
    }

    private static void Nics(DeepInfo deep, List<Finding> findings)
    {
        foreach (var nic in deep.Nics ?? [])
        {
            if (nic.RssEnabled == false)
                findings.Add(new("nic-rss-off", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.6005a4979e69c5d2", ((object?)(nic.Name) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.30b20ebae0b10263"),
                    global::NovaisBoost.Core.Strings.T("legacy.a034a201605136b4"), global::NovaisBoost.Core.Strings.T("legacy.fb7beac4cc200de5")));
            if (nic.ReceiveBuffers is { } buffers and < 256)
                findings.Add(new("nic-buffers", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.e960aff8264cae0f", ((object?)(nic.Name) ?? string.Empty), ((object?)(buffers) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.1d3c705b92163bfb"),
                    global::NovaisBoost.Core.Strings.T("legacy.136f1507e123ac7c"), global::NovaisBoost.Core.Strings.T("legacy.444bf3e9d7225653")));
        }
    }

    private static void Affinity(DeepInfo deep, List<Finding> findings)
    {
        var forced = (deep.Affinity ?? []).Where(item => item.Policy != 0 || item.Mask is not null).ToArray();
        if (forced.Length == 0)
            return;
        var single = forced.Where(item => item.Mask is { } mask && ulong.PopCount(mask) == 1).GroupBy(item => item.Mask).Where(group => group.Count() > 1).ToArray();
        findings.Add(new("interrupt-affinity", single.Length > 0 ? Severity.Warning : Severity.Info,
            global::NovaisBoost.Core.Strings.T("legacy.133532c55645fc85", ((object?)(forced.Length) ?? string.Empty)),
            global::NovaisBoost.Core.Strings.T("legacy.49c3ff9d0cca2753", ((object?)(string.Join(", ", forced.Select(item => item.Device))) ?? string.Empty)) +
            (single.Length > 0 ? global::NovaisBoost.Core.Strings.T("legacy.b514078913c21844") : ""),
            global::NovaisBoost.Core.Strings.T("legacy.9251153db888091f"),
            @"HKLM\SYSTEM\CurrentControlSet\Enum\...\Interrupt Management\Affinity Policy"));
    }

    private static void Usb(DeepInfo deep, List<Finding> findings)
    {
        var devices = deep.Usb ?? [];
        foreach (var group in devices.GroupBy(device => device.Controller))
        {
            var mouse = group.FirstOrDefault(device => device.Kind == UsbDeviceKind.Mouse);
            var heavy = group.Where(device => device.Kind is UsbDeviceKind.Camera or UsbDeviceKind.Capture).ToArray();
            if (mouse is not null && heavy.Length > 0)
                findings.Add(new("usb-shared", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.1e5d35a485f9e76f", ((object?)(string.Join(", ", heavy.Select(device => device.Name))) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.a6c96f93e209bd38", ((object?)(group.Key) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.d39d3a18b9065fba"),
                    global::NovaisBoost.Core.Strings.T("legacy.dfa81c7b512a23e1")));
        }
    }

    private static void Games(HardwareSnapshot pc, DeepInfo deep, List<Finding> findings)
    {
        if (!pc.Volumes.Any(volume => volume.Nvme && volume.FreePercent > 15))
            return;
        var slower = (deep.Games ?? []).Where(game => game.Media == DiskMedia.Ssd && !game.Nvme).ToArray();
        if (slower.Length > 0)
            findings.Add(new("disk-game-sata", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.5cc3a71e5c975239", ((object?)(string.Join(", ", slower.Select(game => game.Name))) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.52ed449296cc5176"),
                global::NovaisBoost.Core.Strings.T("legacy.789e47ff7cd7d92c"), "GameLibrary + MSFT_PhysicalDisk.BusType"));
    }
}

/// <summary>F19 mouse polling test: raw input timestamps while the mouse moves.</summary>
public sealed record PollingResult(double AverageHz, double StabilityPercent, int Samples);

public static class PollingRate
{
    private static readonly int[] NominalRates = [125, 250, 500, 1000, 2000, 4000, 8000];

    /// <summary>
    /// Rate from the intervals between reports (only those shorter than 50 ms, i.e. while moving). Stability is the share of
    /// intervals within 25% of the median.
    /// </summary>
    public static PollingResult? Analyze(IReadOnlyList<double> timestampsMs)
    {
        var intervals = timestampsMs.Zip(timestampsMs.Skip(1), (a, b) => b - a).Where(gap => gap is > 0 and < 50).Order().ToArray();
        if (intervals.Length < 50)
            return null;
        var median = intervals[intervals.Length / 2];
        var stable = intervals.Count(gap => Math.Abs(gap - median) <= median * 0.25);
        return new PollingResult(1000 / intervals.Average(), 100d * stable / intervals.Length, intervals.Length);
    }

    /// <summary>The nominal setting closest to the measured rate (125, 250, 500, 1000, 2000, 4000, 8000 Hz).</summary>
    public static int Nominal(double hz) => NominalRates.MinBy(rate => Math.Abs(Math.Log(rate / hz)));

    public static IReadOnlyList<Finding> Evaluate(PollingResult result, CpuInfo? cpu)
    {
        var findings = new List<Finding>();
        var nominal = Nominal(result.AverageHz);
        if (result.StabilityPercent < 80)
            findings.Add(new("mouse-polling-unstable", Severity.Warning, global::NovaisBoost.Core.Strings.T("legacy.49be8ce8397229c2", ((object?)(result.StabilityPercent) ?? string.Empty), ((object?)(nominal) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.5c9feea728631a2b"),
                global::NovaisBoost.Core.Strings.T("legacy.c48ecf25ae2438fb")));
        if (nominal >= 4000 && cpu is { Cores: < 8 })
            findings.Add(new("mouse-polling-cpu", Severity.Info, global::NovaisBoost.Core.Strings.T("legacy.efb6a1e900f98c89", ((object?)(nominal) ?? string.Empty), ((object?)(cpu.Cores) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.ce25d4a4586f2549"),
                global::NovaisBoost.Core.Strings.T("legacy.6289608e59d6a693")));
        return findings;
    }
}

/// <summary>F19 streaming: bitrate from the measured upload, and the Guardian's OBS core split.</summary>
public static class StreamSettings
{
    /// <summary>Suggested video bitrate (kbps): 75% of the upload, capped by the platform.</summary>
    public static int SuggestBitrate(double uploadMbps, string platform)
    {
        var cap = platform.ToLowerInvariant() switch { "twitch" => 6000, "kick" => 8000, "youtube" => 20000, _ => 6000 };
        return (int)Math.Clamp(Math.Round(uploadMbps * 1000 * 0.75 / 500) * 500, 0, cap);
    }
}
