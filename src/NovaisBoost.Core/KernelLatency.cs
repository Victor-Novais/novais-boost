namespace NovaisBoost.Core;

// ---------------------------------------------------------------- DPC/ISR latency per driver (F12)

public enum KernelEventKind { ImageLoad, Dpc, Isr, ReadyThread, ContextSwitch }

/// <summary>
/// One event of a kernel trace. ImageLoad: a driver mapped at [Address, Address + Size). Dpc/Isr: a routine at
/// Address that ran for DurationMicroseconds.
/// </summary>
/// ReadyThread/ContextSwitch: ThreadId became ready, or started running on Processor, at TimestampMicroseconds.
public sealed record KernelEvent(KernelEventKind Kind, ulong Address, double DurationMicroseconds = 0, ulong Size = 0, string? FileName = null,
    int ThreadId = 0, int Processor = 0, double TimestampMicroseconds = 0, int ProcessId = 0,
    string? ProcessName = null, int OldThreadId = 0, int OldProcessId = 0, string? OldProcessName = null,
    bool OldThreadTerminated = false);

/// <summary>Records DPC, ISR and image load events from the Windows kernel (ETW). The fake in the tests replays a recording.</summary>
public interface IKernelTrace
{
    /// <summary>Calls <paramref name="sink"/> for each event until <paramref name="duration"/> passes or the token is cancelled.</summary>
    void Record(TimeSpan duration, Action<KernelEvent> sink, CancellationToken cancel = default);
}

public sealed record DriverLatency(string Module, string? Hint, long DpcCount, long IsrCount,
    double MaxDpcMicroseconds, double MaxIsrMicroseconds, double TotalMicroseconds)
{
    public double MaxMicroseconds => Math.Max(MaxDpcMicroseconds, MaxIsrMicroseconds);
}

/// <param name="ByMax">Top drivers by their longest single DPC/ISR.</param>
/// <param name="ByTotal">Top drivers by total time spent in DPC/ISR.</param>
public sealed record KernelLatencyReport(TimeSpan Duration, long Events, IReadOnlyList<DriverLatency> ByMax,
    IReadOnlyList<DriverLatency> ByTotal, IReadOnlyList<Finding> Findings, SchedulingReport? Scheduling = null)
{
    public double MaxMicroseconds => ByMax.Count == 0 ? 0 : ByMax[0].MaxMicroseconds;

    /// <summary>F35.9: the USB 3 host controller driver (USBXHCI.SYS), even when it is not in the top 10.</summary>
    public DriverLatency? UsbController { get; init; }

    /// <summary>F45.1: observed placement of known game threads, when the CPU and its topology can be classified.</summary>
    public GameThreadPlacementReport? GamePlacement { get; init; }

    /// <summary>F45.2: CPU time observed for each game's busiest known thread during the capture window.</summary>
    public GameThreadSaturationReport? GameSaturation { get; init; }
}

/// <summary>
/// Streams kernel events and keeps only per-routine totals (millions of DPCs per minute fit in a few KB).
/// Routines are mapped to drivers at the end, so the order of image and DPC events does not matter.
/// </summary>
public sealed class KernelLatencyAccumulator
{
    private readonly GameThreadPlacementAccumulator? _gamePlacement;
    private readonly GameThreadSaturationAccumulator? _gameSaturation;
    private readonly List<(ulong Base, ulong End, string Name)> _images = [];
    private readonly Dictionary<ulong, Routine> _routines = [];
    private readonly SchedulingAccumulator _scheduling = new();
    private long _events;

    public KernelLatencyAccumulator(GameThreadPlacementAccumulator? gamePlacement = null,
        GameThreadSaturationAccumulator? gameSaturation = null)
    {
        _gamePlacement = gamePlacement;
        _gameSaturation = gameSaturation;
    }

    public void Add(KernelEvent item)
    {
        switch (item.Kind)
        {
            case KernelEventKind.ImageLoad when item.Size > 0 && !string.IsNullOrWhiteSpace(item.FileName):
                _images.Add((item.Address, item.Address + item.Size, KernelLatencyAnalysis.ModuleName(item.FileName)));
                break;
            case KernelEventKind.Dpc or KernelEventKind.Isr when item.DurationMicroseconds >= 0 && double.IsFinite(item.DurationMicroseconds):
                _events++;
                if (!_routines.TryGetValue(item.Address, out var routine))
                    _routines[item.Address] = routine = new Routine();
                routine.Add(item.Kind, item.DurationMicroseconds);
                break;
            case KernelEventKind.ReadyThread:
                _scheduling.Ready(item.ThreadId, item.TimestampMicroseconds);
                break;
            case KernelEventKind.ContextSwitch:
                _scheduling.Switch(item.ThreadId, item.Processor, item.TimestampMicroseconds);
                _gamePlacement?.Add(item);
                _gameSaturation?.Add(item);
                break;
        }
    }

    public KernelLatencyReport Build(TimeSpan duration)
    {
        var images = _images.OrderBy(image => image.Base).ToArray();
        string Resolve(ulong address)
        {
            // Last image that starts at or before the address, and contains it.
            int low = 0, high = images.Length - 1, found = -1;
            while (low <= high)
            {
                var middle = (low + high) / 2;
                if (images[middle].Base <= address) { found = middle; low = middle + 1; }
                else high = middle - 1;
            }
            return found >= 0 && address < images[found].End ? images[found].Name : KernelLatencyAnalysis.UnknownModule;
        }

        var drivers = _routines.GroupBy(pair => Resolve(pair.Key), StringComparer.OrdinalIgnoreCase)
            .Select(group => new DriverLatency(group.Key, KernelLatencyAnalysis.Hint(group.Key),
                group.Sum(pair => pair.Value.DpcCount), group.Sum(pair => pair.Value.IsrCount),
                group.Max(pair => pair.Value.MaxDpc), group.Max(pair => pair.Value.MaxIsr), group.Sum(pair => pair.Value.Total)))
            .ToArray();
        var byMax = drivers.OrderByDescending(driver => driver.MaxMicroseconds).Take(KernelLatencyAnalysis.Top).ToArray();
        var byTotal = drivers.OrderByDescending(driver => driver.TotalMicroseconds).Take(KernelLatencyAnalysis.Top).ToArray();
        var gamePlacement = _gamePlacement?.Build();
        var gameSaturation = _gameSaturation?.Build(duration);
        return new KernelLatencyReport(duration, _events, byMax, byTotal,
            [.. KernelLatencyAnalysis.Evaluate(drivers), .. gamePlacement?.Findings ?? [], .. gameSaturation?.Findings ?? []], _scheduling.Build(duration))
        {
            UsbController = drivers.Where(driver => driver.Module.StartsWith("usbxhci", StringComparison.OrdinalIgnoreCase))
                .MaxBy(driver => driver.MaxMicroseconds),
            GamePlacement = gamePlacement,
            GameSaturation = gameSaturation
        };
    }

    private sealed class Routine
    {
        public long DpcCount, IsrCount;
        public double MaxDpc, MaxIsr, Total;

        public void Add(KernelEventKind kind, double microseconds)
        {
            Total += microseconds;
            if (kind == KernelEventKind.Dpc)
            {
                DpcCount++;
                MaxDpc = Math.Max(MaxDpc, microseconds);
            }
            else
            {
                IsrCount++;
                MaxIsr = Math.Max(MaxIsr, microseconds);
            }
        }
    }
}

public static class KernelLatencyAnalysis
{
    public const double WarningMicroseconds = 500;
    public const double CriticalMicroseconds = 1000;
    public const int Top = 10;
    public const string UnknownModule = "(desconhecido)";

    private static readonly Lazy<IReadOnlyList<DriverHint>> Hints = new(DataCatalog.DriverHints);

    /// <summary>"\SystemRoot\System32\drivers\nvlddmkm.sys" → "nvlddmkm.sys".</summary>
    public static string ModuleName(string path)
    {
        var name = path.Replace('/', '\\');
        var slash = name.LastIndexOf('\\');
        return slash >= 0 ? name[(slash + 1)..] : name;
    }

    public static DriverHint? FindHint(string module) => Hints.Value
        .FirstOrDefault(hint => ModuleName(module).StartsWith(hint.Prefix, StringComparison.OrdinalIgnoreCase));

    public static string? Hint(string module) => FindHint(module) is { } hint ? Strings.T(hint.Text) : null;

    public static KernelLatencyReport Analyze(IEnumerable<KernelEvent> events, TimeSpan duration)
    {
        var accumulator = new KernelLatencyAccumulator();
        foreach (var item in events)
            accumulator.Add(item);
        return accumulator.Build(duration);
    }

    public static Severity? Classify(double maxMicroseconds) => maxMicroseconds switch
    {
        >= CriticalMicroseconds => Severity.Critical,
        >= WarningMicroseconds => Severity.Warning,
        _ => null
    };

    internal static IReadOnlyList<Finding> Evaluate(IEnumerable<DriverLatency> drivers) => drivers
        .Where(driver => Classify(driver.MaxMicroseconds) is not null)
        .OrderByDescending(driver => driver.MaxMicroseconds)
        .Select(driver => new Finding($"dpc-driver-{driver.Module.ToLowerInvariant()}", Classify(driver.MaxMicroseconds)!.Value,
            global::NovaisBoost.Core.Strings.T("legacy.1328fb701a986b06", driver.Module, driver.MaxMicroseconds),
            global::NovaisBoost.Core.Strings.T("legacy.ce7c1b40588e19db", WarningMicroseconds) +
            $"({driver.DpcCount + driver.IsrCount} chamadas, {driver.TotalMicroseconds / 1000:0.0} ms no total).",
            driver.Hint is { } hint ? char.ToUpperInvariant(hint[0]) + hint[1..] + "."
                : global::NovaisBoost.Core.Strings.T("legacy.cfd82242552bc43f")))
        .ToArray();
}
