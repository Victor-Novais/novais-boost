using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Core;

/// <summary>F36 rules over the new system, storage, memory and live telemetry metrics.</summary>
public static class F36Diagnostics
{
    public static void Evaluate(HardwareSnapshot pc, IReadOnlyList<MetricSample> samples, List<Finding> findings)
    {
        var latest = samples.Where(sample => sample.Value is not null).GroupBy(sample => sample.MetricId)
            .ToDictionary(group => group.Key, group => group.OrderByDescending(sample => sample.Timestamp).First(), StringComparer.Ordinal);
        double? Value(string id) => latest.GetValueOrDefault(id)?.Value;
        bool AtLeast(string id, double threshold) => Value(id) is { } value && value >= threshold;

        foreach (var device in pc.Deep?.Storage?.Devices ?? [])
            if (device.Pcie is { } link && link.CurrentWidth > 0 && link.MaxWidth > link.CurrentWidth ||
                device.Pcie is { } generation && generation.CurrentGeneration > 0 && generation.MaxGeneration > generation.CurrentGeneration)
                Add(findings, "nvme-link-reduced", "nvme", global::NovaisBoost.Core.Strings.T("legacy.bd2313aa601dc250", ((object?)(device.Name) ?? string.Empty), ((object?)(device.Pcie!.CurrentWidth) ?? string.Empty), ((object?)(device.Pcie.CurrentGeneration) ?? string.Empty), ((object?)(device.Pcie.MaxWidth) ?? string.Empty), ((object?)(device.Pcie.MaxGeneration) ?? string.Empty)),
                    "CfgMgr32 DEVPKEY_PciDevice_CurrentLinkSpeed/Width");
        if (pc.Deep?.Storage?.Devices is { Count: > 0 } storage && storage.All(device => string.IsNullOrWhiteSpace(device.Driver)))
            Add(findings, "storage-driver-missing", "storage-driver", global::NovaisBoost.Core.Strings.T("legacy.1cb9b6291c80f732"), "driverquery /fo csv");

        var ranks = latest.GetValueOrDefault("RM-14") is { } rankSample
            ? samples.Where(sample => sample.MetricId == "RM-14" && sample.Timestamp == rankSample.Timestamp).Select(sample => sample.Value).OfType<double>().Distinct().Count()
            : 0;
        if (ranks > 1)
            Add(findings, "ram-rank-mixed", "ram-rank", global::NovaisBoost.Core.Strings.T("legacy.b4f358538bff2f3f"), "SMBIOS tipo 17 Attributes");
        if (AtLeast("RM-17", 100_000))
            Add(findings, "page-faults-high", "page-faults", $"Page faults: {Value("RM-17"):0}/s.", "PDH Memory\\Page Faults/sec");
        if (AtLeast("RM-18", 10))
            Add(findings, "hard-faults-high", "hard-faults", $"Hard faults: {Value("RM-18"):0}/s.", "PDH Memory\\Pages Input/sec");
        if (!findings.Any(finding => finding.Id == "gpu-power-limit") && AtLeast("GP-12", 1) && AtLeast("GP-01", 80) && !AtLeast("GP-05", 85))
            Add(findings, "gpu-power-headroom", "gpu-power", global::NovaisBoost.Core.Strings.T("legacy.6e3f8177bb62a39b"), "NVML clocks event reasons + utilization + temperature");
        if (AtLeast("CP-05", 90) && Value("CP-04") is < 60)
            Add(findings, "e-core-bound", "e-core", global::NovaisBoost.Core.Strings.T("legacy.1b45a7b47ac7a5e0"), "PDH Processor Information + CPU Sets");
        if (AtLeast("CP-14", 80) && AtLeast("LT-10", 5))
            Add(findings, "cstate-latency", "cstate", global::NovaisBoost.Core.Strings.T("legacy.298dbc74ad33ec62"), "PDH C-state residency + ETW DPC");
        if (AtLeast("SY-23", 1))
            Add(findings, "device-errors", "device", global::NovaisBoost.Core.Strings.T("legacy.ed75bc90c49aa0b4", ((object?)(Value("SY-23")) ?? string.Empty)), "Win32_PnPEntity.ConfigManagerErrorCode");
        if (Value("SY-04") is > 60_000)
            Add(findings, "boot-slow", "boot", global::NovaisBoost.Core.Strings.T("legacy.fe1310c556ab02d9", ((object?)(Value("SY-04") / 1000) ?? string.Empty)), "Diagnostics-Performance Event ID 100");
        if (Value("SY-21") is 0)
            Add(findings, "firewall-off", "firewall", global::NovaisBoost.Core.Strings.T("legacy.1804f76f1701aefd"), "MSFT_NetFirewallProfile.Enabled");
        if (Value("SY-22") is 1 && pc.Deep?.System?.UpdatesPending is true)
            Add(findings, "updates-pending", "updates", global::NovaisBoost.Core.Strings.T("legacy.1b8905046a285cc2"), "Microsoft.Update.Session search");
        if (Value("SY-22") is 1 && pc.Deep?.System?.RestartPending is true)
            Add(findings, "restart-pending", "restart", global::NovaisBoost.Core.Strings.T("legacy.e1ee03b1529e10ec"), "Windows Update/Component Based Servicing registry markers");
        var vram = samples.Where(sample => sample.MetricId is "GP-13" or "GP-14" && sample.Value is not null)
            .GroupBy(sample => sample.Dimension, StringComparer.OrdinalIgnoreCase);
        if (vram.Any(group => group.Any(sample => sample.MetricId == "GP-13" && group.FirstOrDefault(item => item.MetricId == "GP-14")?.Value is { } budget && sample.Value > budget)))
            Add(findings, "vram-over-budget", "vram", global::NovaisBoost.Core.Strings.T("legacy.503d095d7c78d3bd"), "NVML/DXGI QueryVideoMemoryInfo");
        if (AtLeast("DK-08", 2))
            Add(findings, "disk-queue-high", "disk-queue", global::NovaisBoost.Core.Strings.T("legacy.6e5a78b2f66b41f5", ((object?)(Value("DK-08")) ?? string.Empty)), "PDH PhysicalDisk\\Current Disk Queue Length");
    }

    private static void Add(List<Finding> findings, string id, string key, string detail, string source) =>
        findings.Add(new Finding(id, Severity.Warning, Strings.T($"diagnostic.f36.{key}.title"), detail,
            Strings.T($"diagnostic.f36.{key}.advice"), source));
}
