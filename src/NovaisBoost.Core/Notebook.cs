namespace NovaisBoost.Core;

public enum PowerSource { Unknown, Ac, Battery }

/// <summary>Battery facts reported by the Windows battery provider. Missing fields stay null.</summary>
public sealed record BatteryHealth(
    int? Status,
    int? ChargePercent,
    int? EstimatedRuntimeMinutes,
    int? DesignCapacityMwh,
    int? FullChargeCapacityMwh,
    int? CycleCount,
    double? WearPercent)
{
    public static double? Wear(int? design, int? full) => design is > 0 && full is >= 0
        ? Math.Clamp(100d * (design.Value - full.Value) / design.Value, 0, 100) : null;
}

/// <summary>Low-cost live battery reading used by the monitor. It never changes a power policy.</summary>
public sealed record BatteryTelemetryReading(
    PowerSource PowerSource,
    int? ChargePercent,
    double? DischargeWatts,
    int? EstimatedRuntimeMinutes,
    string Source)
{
    public int? BatteryStatus { get; init; }
    public double? WearPercent { get; init; }
    public int? CycleCount { get; init; }
}

public enum InternalDisplayPath { Unknown, Integrated, Discrete, Hybrid }

/// <summary>Read-only Optimus/Advanced Optimus/MUX evidence. It never changes the graphics mode.</summary>
public sealed record HybridGraphicsInfo(
    bool HasIntegrated,
    bool HasDiscrete,
    InternalDisplayPath InternalDisplay,
    string Source,
    string? Note = null)
{
    public bool IsHybrid => HasIntegrated && HasDiscrete;
}

public sealed record ThermalStatus(double? TemperatureC, double? MaximumFrequencyPercent, string Source);

/// <summary>Manufacturer mode is advice only until an official public API is available.</summary>
public sealed record ManufacturerModeAdvice(string Manufacturer, string? Product, string Recommendation, string Source,
    bool OfficialWriteApiAvailable = false);

public sealed record NotebookDiagnostics(
    PowerSource PowerSource,
    BatteryHealth? Battery = null,
    HybridGraphicsInfo? Graphics = null,
    ThermalStatus? Thermal = null,
    ManufacturerModeAdvice? ManufacturerMode = null);

public static class NotebookRules
{
    public static string? BatteryHostileReason(HardwareSnapshot pc)
    {
        if (pc.Os.FormFactor == FormFactor.Desktop)
            return null;
        if (pc.Os.FormFactor == FormFactor.Laptop && !pc.Os.OnBattery)
            return null;
        return pc.Os.FormFactor == FormFactor.Laptop
            ? global::NovaisBoost.Core.Strings.T("legacy.c2871567c4076300")
            : global::NovaisBoost.Core.Strings.T("legacy.64237221d033ae9e");
    }

    public static string GraphicsAdvice(HybridGraphicsInfo graphics) => graphics.InternalDisplay switch
    {
        InternalDisplayPath.Integrated when graphics.IsHybrid =>
            global::NovaisBoost.Core.Strings.T("legacy.d09aa17bc7aec88c"),
        InternalDisplayPath.Discrete => global::NovaisBoost.Core.Strings.T("legacy.21b2152952928302"),
        InternalDisplayPath.Hybrid => global::NovaisBoost.Core.Strings.T("legacy.a3fdf4dc863ed3dd"),
        _ when graphics.IsHybrid => global::NovaisBoost.Core.Strings.T("legacy.d8e6810b51a3a43a"),
        _ => global::NovaisBoost.Core.Strings.T("legacy.7d088c31f87ba57d")
    };
}
