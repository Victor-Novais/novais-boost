namespace NovaisBoost.Core;

/// <summary>Catalog coverage limits optimization levels independently of the read-only diagnostic.</summary>
public sealed record HardwareCoverage(bool CpuClassified, bool GraphicsClassified)
{
    public bool SafeOnly => !CpuClassified || !GraphicsClassified;
    public string? ProfileReportCommand => SafeOnly ? "--doctor --json" : null;

    public TweakLevel Limit(TweakLevel level) => SafeOnly ? TweakLevel.Safe : level;

    public string? BlockReason(TweakLevel level) =>
        level > TweakLevel.Safe && SafeOnly ? Strings.T("hardware.safeOnly") : null;

    public static HardwareCoverage For(HardwareSnapshot pc) => new(
        pc.Cpu?.Classification is not null,
        pc.Gpus.Count > 0 && pc.Gpus.All(gpu => gpu.Classification is not null));
}
