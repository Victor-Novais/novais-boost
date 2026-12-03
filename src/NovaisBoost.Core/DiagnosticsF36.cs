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
                Add(findings, "nvme-link-reduced", "nvme", $"{device.Name}: x{device.Pcie!.CurrentWidth}/Gen {device.Pcie.CurrentGeneration} de x{device.Pcie.MaxWidth}/Gen {device.Pcie.MaxGeneration}",
                    "CfgMgr32 DEVPKEY_PciDevice_CurrentLinkSpeed/Width");
        if (pc.Deep?.Storage?.Devices is { Count: > 0 } storage && storage.All(device => string.IsNullOrWhiteSpace(device.Driver)))
            Add(findings, "storage-driver-missing", "storage-driver", "Nenhum driver do controlador de armazenamento foi identificado.", "driverquery /fo csv");

        var ranks = latest.GetValueOrDefault("RM-14") is { } rankSample
            ? samples.Where(sample => sample.MetricId == "RM-14" && sample.Timestamp == rankSample.Timestamp).Select(sample => sample.Value).OfType<double>().Distinct().Count()
            : 0;
        if (ranks > 1)
            Add(findings, "ram-rank-mixed", "ram-rank", "Os módulos informam ranks diferentes.", "SMBIOS tipo 17 Attributes");
        if (AtLeast("RM-17", 100_000))
            Add(findings, "page-faults-high", "page-faults", $"Page faults: {Value("RM-17"):0}/s.", "PDH Memory\\Page Faults/sec");
        if (AtLeast("RM-18", 10))
            Add(findings, "hard-faults-high", "hard-faults", $"Hard faults: {Value("RM-18"):0}/s.", "PDH Memory\\Pages Input/sec");
        if (!findings.Any(finding => finding.Id == "gpu-power-limit") && AtLeast("GP-12", 1) && AtLeast("GP-01", 80) && !AtLeast("GP-05", 85))
            Add(findings, "gpu-power-headroom", "gpu-power", "A GPU está limitada por potência sem estar quente.", "NVML clocks event reasons + utilization + temperature");
        if (AtLeast("CP-05", 90) && Value("CP-04") is < 60)
            Add(findings, "e-core-bound", "e-core", "Os E-cores estão muito ocupados enquanto os P-cores estão relativamente livres.", "PDH Processor Information + CPU Sets");
        if (AtLeast("CP-14", 80) && AtLeast("LT-10", 5))
            Add(findings, "cstate-latency", "cstate", "C-states profundos coincidem com latência DPC elevada.", "PDH C-state residency + ETW DPC");
        if (AtLeast("SY-23", 1))
            Add(findings, "device-errors", "device", $"{Value("SY-23"):0} dispositivo(s) com erro no Gerenciador de Dispositivos.", "Win32_PnPEntity.ConfigManagerErrorCode");
        if (Value("SY-04") is > 60_000)
            Add(findings, "boot-slow", "boot", $"Inicialização em {Value("SY-04") / 1000:0}s.", "Diagnostics-Performance Event ID 100");
        if (Value("SY-21") is 0)
            Add(findings, "firewall-off", "firewall", "Nenhum perfil do Firewall do Windows está habilitado.", "MSFT_NetFirewallProfile.Enabled");
        if (Value("SY-22") is 1 && pc.Deep?.System?.UpdatesPending is true)
            Add(findings, "updates-pending", "updates", "Há atualizações do Windows pendentes.", "Microsoft.Update.Session search");
        if (Value("SY-22") is 1 && pc.Deep?.System?.RestartPending is true)
            Add(findings, "restart-pending", "restart", "O Windows aguarda reinicialização para concluir uma alteração.", "Windows Update/Component Based Servicing registry markers");
        var vram = samples.Where(sample => sample.MetricId is "GP-13" or "GP-14" && sample.Value is not null)
            .GroupBy(sample => sample.Dimension, StringComparer.OrdinalIgnoreCase);
        if (vram.Any(group => group.Any(sample => sample.MetricId == "GP-13" && group.FirstOrDefault(item => item.MetricId == "GP-14")?.Value is { } budget && sample.Value > budget)))
            Add(findings, "vram-over-budget", "vram", "O uso da VRAM ultrapassou o orçamento informado pelo DXGI.", "NVML/DXGI QueryVideoMemoryInfo");
        if (AtLeast("DK-08", 2))
            Add(findings, "disk-queue-high", "disk-queue", $"Fila do disco: {Value("DK-08"):0.##} requisições.", "PDH PhysicalDisk\\Current Disk Queue Length");
    }

    private static void Add(List<Finding> findings, string id, string key, string detail, string source) =>
        findings.Add(new Finding(id, Severity.Warning, Strings.T($"diagnostic.f36.{key}.title"), detail,
            Strings.T($"diagnostic.f36.{key}.advice"), source));
}
