using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

/// <summary>Base for PDH sources that read wildcard counters; the query is opened once and collected every tick.</summary>
internal abstract class PdhQuerySource(IPdhApi? api) : ITelemetrySource
{
    private PdhCounterQuery? _query;

    public abstract TelemetrySourceDescriptor Descriptor { get; }
    protected abstract IReadOnlyList<string> Paths { get; }

    public bool Start()
    {
        _query ??= PdhCounterQuery.Open(Paths, api);
        return _query is not null;
    }

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp) => Map(_query?.Collect() == true ? _query : null, timestamp);

    /// <param name="query">Null when the tick could not be collected: every metric is then reported as unavailable.</param>
    protected abstract IEnumerable<MetricSample> Map(PdhCounterQuery? query, DateTimeOffset timestamp);

    public void Stop()
    {
        _query?.Dispose();
        _query = null;
    }

    protected static IReadOnlyList<(string Instance, double Value)> Array(PdhCounterQuery? query, string path) => query?.ReadArray(path) ?? [];
}

/// <summary>F36.1: per-core load and clocks, P × E cores, throttling and C-states.</summary>
internal sealed class CpuCoresSource(IPdhApi? api = null, CpuTopology? topology = null) : PdhQuerySource(api)
{
    internal const string Utility = @"\Processor Information(*)\% Processor Utility";
    internal const string Performance = @"\Processor Information(*)\% Processor Performance";
    internal const string Frequency = @"\Processor Information(*)\Processor Frequency";
    internal const string C1 = @"\Processor Information(*)\% C1 Time";
    internal const string C2 = @"\Processor Information(*)\% C2 Time";
    internal const string C3 = @"\Processor Information(*)\% C3 Time";
    internal const string Limit = @"\Processor Information(_Total)\% Performance Limit";

    public static readonly TelemetrySourceDescriptor Description = new("pdh-cpu",
        System.Array.AsReadOnly(new[] { "CP-02", "CP-04", "CP-05", "CP-06", "CP-07", "CP-11", "CP-14" }),
        new(TimeSpan.FromMilliseconds(15), TimeSpan.FromMilliseconds(3)));
    private readonly CpuTopology? _topology = topology ?? CpuTopologyReader.TryRead();

    public override TelemetrySourceDescriptor Descriptor => Description;
    protected override IReadOnlyList<string> Paths { get; } = [Utility, Performance, Frequency, C1, C2, C3, Limit];

    protected override IEnumerable<MetricSample> Map(PdhCounterQuery? query, DateTimeOffset timestamp) =>
        CpuCoreMetrics.Samples(new CpuCounterSnapshot(Array(query, Utility), Array(query, Performance), Array(query, Frequency),
            Array(query, C1), Array(query, C2), Array(query, C3), query?.Read(Limit)), _topology, timestamp);
}

/// <summary>F36.14/F36.15: disk latency, queue, active time and per-process I/O.</summary>
internal sealed class DiskCountersSource(IPdhApi? api = null) : PdhQuerySource(api)
{
    internal const string Latency = @"\PhysicalDisk(_Total)\Avg. Disk sec/Transfer";
    internal const string Queue = @"\PhysicalDisk(_Total)\Current Disk Queue Length";
    internal const string Idle = @"\PhysicalDisk(_Total)\% Idle Time";
    internal const string ProcessIo = @"\Process(*)\IO Data Bytes/sec";

    public static readonly TelemetrySourceDescriptor Description = new("pdh-disk",
        System.Array.AsReadOnly(new[] { "DK-07", "DK-08", "DK-09", "SY-12" }), new(TimeSpan.FromMilliseconds(25), TimeSpan.FromMilliseconds(4)));

    public override TelemetrySourceDescriptor Descriptor => Description;
    protected override IReadOnlyList<string> Paths { get; } = [Latency, Queue, Idle, ProcessIo];

    protected override IEnumerable<MetricSample> Map(PdhCounterQuery? query, DateTimeOffset timestamp) =>
        DiskCounterMetrics.Samples(query?.Read(Latency), query?.Read(Queue), query?.Read(Idle), Array(query, ProcessIo), timestamp);
}

/// <summary>F36.8: GPU engine load for any vendor (WDDM counters).</summary>
internal sealed class GpuEngineSource(IPdhApi? api = null) : PdhQuerySource(api)
{
    internal const string Engines = @"\GPU Engine(*)\Utilization Percentage";

    public static readonly TelemetrySourceDescriptor Description = new("pdh-gpu",
        System.Array.AsReadOnly(new[] { "GP-18" }), new(TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(4)));

    public override TelemetrySourceDescriptor Descriptor => Description;
    protected override IReadOnlyList<string> Paths { get; } = [Engines];

    protected override IEnumerable<MetricSample> Map(PdhCounterQuery? query, DateTimeOffset timestamp) =>
        GpuEngineMetrics.Samples(Array(query, Engines), timestamp);
}

/// <summary>F36.5: optional Windows Power Meter counter. A missing object is a normal unavailable reading.</summary>
internal sealed class EnergyMeterSource(IPdhApi? api = null) : ITelemetrySource
{
    internal const string Power = @"\Power Meter(_Total)\Power";
    private static readonly string[] CandidatePaths = [Power, @"\Power Meter(*)\Power"];
    public static readonly TelemetrySourceDescriptor Description = new("energy-meter", ["CP-08"],
        new(TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(1)));
    private readonly IPdhApi? _api = api;
    private PdhCounterQuery? _query;

    public TelemetrySourceDescriptor Descriptor => Description;
    public bool Start()
    {
        _query ??= PdhCounterQuery.Open(CandidatePaths, _api);
        return _query is not null;
    }

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        _query?.Collect();
        var value = CandidatePaths.Select(path => _query?.Read(path)).FirstOrDefault(item => item.HasValue);
        yield return ExistingMetrics.Number("CP-08", timestamp, value, "PDH Power Meter\\Power");
    }

    public void Stop()
    {
        _query?.Dispose();
        _query = null;
    }
}
