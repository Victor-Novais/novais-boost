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
            ? "requer o notebook na tomada; não reduzimos a autonomia nem elevamos o calor na bateria"
            : "requer confirmação de que o computador está na tomada";
    }

    public static string GraphicsAdvice(HybridGraphicsInfo graphics) => graphics.InternalDisplay switch
    {
        InternalDisplayPath.Integrated when graphics.IsHybrid =>
            "A tela interna está ligada à iGPU; o jogo na dGPU passa por cópia de quadros e pode perder FPS. Use um monitor externo ou o modo MUX/Only dGPU do fabricante, se disponível.",
        InternalDisplayPath.Discrete => "A tela interna está ligada diretamente à GPU dedicada.",
        InternalDisplayPath.Hybrid => "O notebook alterna a ligação do painel interno; valide o modo do fabricante antes de comparar FPS.",
        _ when graphics.IsHybrid => "Há iGPU e GPU dedicada; a ligação do painel interno não pôde ser confirmada.",
        _ => "Não há evidência suficiente para recomendar uma troca de modo gráfico."
    };
}
