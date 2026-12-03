using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

internal readonly record struct TelemetryCost(TimeSpan Wall, TimeSpan Cpu)
{
    public static TelemetryCost operator +(TelemetryCost left, TelemetryCost right) => new(left.Wall + right.Wall, left.Cpu + right.Cpu);
    public bool Fits(TelemetryCost limit) => Wall <= limit.Wall && Cpu <= limit.Cpu;
    public bool IsValid => Wall >= TimeSpan.Zero && Cpu >= TimeSpan.Zero && Cpu <= Wall;
}

internal sealed record TelemetrySourceDescriptor(string Id, IReadOnlyList<string> MetricIds, TelemetryCost Cost);

internal interface ITelemetrySource
{
    TelemetrySourceDescriptor Descriptor { get; }
    bool Start();
    IEnumerable<MetricSample> Sample(DateTimeOffset timestamp);
    void Stop();
}

internal enum TelemetrySourceState { Waiting, Active, Unavailable, OverBudget, Failed, Stopped }

/// <summary>Runs the local readers on one caller loop. All samples in a tick share a monotonic timestamp.</summary>
internal sealed class TelemetryHost : IDisposable
{
    /// <summary>The monitor samples once per second; 250 ms of wall time and 25 ms of CPU per tick leave the PC free.</summary>
    internal static readonly TelemetryCost MonitorBudget = new(TimeSpan.FromMilliseconds(250), TimeSpan.FromMilliseconds(25));

    /// <summary>
    /// A source is closed only after this many slow samples in a row. One slow sample is usually the system being busy
    /// (BUG-15: a single hiccup used to switch PDH off for the rest of a 10-minute monitor session).
    /// </summary>
    internal const int MaxConsecutiveOverruns = 3;
    private readonly SourceSlot[] _sources;
    private readonly TimeProvider _clock;
    private readonly TelemetryCost _budget;
    private readonly IActionLog _log;
    private readonly long _origin;
    private bool _started;
    private bool _disposed;

    public TelemetryHost(MetricCatalog catalog, IEnumerable<ITelemetrySource> sources, TelemetryCost budget,
        IActionLog log, TimeProvider? clock = null, int capacity = 120)
    {
        if (!budget.IsValid)
            throw new ArgumentOutOfRangeException(nameof(budget));
        _clock = clock ?? TimeProvider.System;
        _budget = budget;
        _log = log;
        _sources = sources.Select(source => new SourceSlot(source)).ToArray();
        ValidateSources(catalog);
        _origin = _clock.GetTimestamp();
        Session = new TelemetrySession(catalog, _clock.GetUtcNow(), capacity);
    }

    public TelemetrySession Session { get; }

    public IReadOnlyDictionary<string, TelemetrySourceState> States =>
        _sources.ToDictionary(slot => slot.Source.Descriptor.Id, slot => slot.State, StringComparer.Ordinal);

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_started)
            return;
        _started = true;
        var spent = new TelemetryCost();
        foreach (var slot in _sources)
        {
            var cost = spent + slot.Source.Descriptor.Cost;
            if (!cost.Fits(_budget))
            {
                slot.State = TelemetrySourceState.OverBudget;
                _log.Warning($"Telemetry source '{slot.Source.Descriptor.Id}' exceeds the sampling budget.");
                continue;
            }

            try
            {
                if (slot.Source.Start())
                {
                    slot.State = TelemetrySourceState.Active;
                    spent = cost;
                }
                else
                    Stop(slot, TelemetrySourceState.Unavailable);
            }
            catch (Exception error) when (Recoverable(error))
            {
                Fail(slot, error);
            }
        }
    }

    public void Sample()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_started)
            throw new InvalidOperationException("Telemetry host has not been started.");
        var tick = _clock.GetTimestamp();
        var timestamp = At(tick);
        foreach (var slot in _sources.Where(slot => slot.State == TelemetrySourceState.Active))
        {
            var before = _clock.GetTimestamp();
            if (_clock.GetElapsedTime(tick, before) > _budget.Wall)
                break;
            try
            {
                foreach (var reading in slot.Source.Sample(timestamp))
                {
                    if (!slot.Metrics.Contains(reading.MetricId))
                        throw new InvalidDataException($"Telemetry source '{slot.Source.Descriptor.Id}' returned undeclared metric {reading.MetricId}.");
                    Session.Record(reading with { Timestamp = timestamp });
                }
                if (_clock.GetElapsedTime(before) <= _budget.Wall)
                    slot.Overruns = 0;
                else if (++slot.Overruns >= MaxConsecutiveOverruns)
                {
                    _log.Warning($"Telemetry source '{slot.Source.Descriptor.Id}' exceeded the measured sampling budget {slot.Overruns} times in a row.");
                    Stop(slot, TelemetrySourceState.OverBudget);
                }
            }
            catch (Exception error) when (Recoverable(error))
            {
                Fail(slot, error);
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Session.Stop(At(_clock.GetTimestamp()));
        foreach (var slot in _sources.Where(slot => slot.State == TelemetrySourceState.Active))
            Stop(slot, TelemetrySourceState.Stopped);
    }

    private DateTimeOffset At(long timestamp) => Session.StartedAt + _clock.GetElapsedTime(_origin, timestamp);

    private void Fail(SourceSlot slot, Exception error)
    {
        _log.Warning($"Telemetry source '{slot.Source.Descriptor.Id}' failed: {error.Message}");
        Stop(slot, TelemetrySourceState.Failed);
    }

    private void Stop(SourceSlot slot, TelemetrySourceState state)
    {
        slot.State = state;
        try
        {
            slot.Source.Stop();
        }
        catch (Exception error) when (Recoverable(error))
        {
            _log.Warning($"Could not close telemetry source '{slot.Source.Descriptor.Id}': {error.Message}");
        }
    }

    private void ValidateSources(MetricCatalog catalog)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var slot in _sources)
        {
            var descriptor = slot.Source.Descriptor;
            if (string.IsNullOrWhiteSpace(descriptor.Id) || !ids.Add(descriptor.Id) || !descriptor.Cost.IsValid ||
                slot.Metrics.Count == 0 || slot.Metrics.Count != descriptor.MetricIds.Count || slot.Metrics.Any(id => catalog.Find(id) is null))
                throw new ArgumentException($"Invalid telemetry source '{descriptor.Id}'.");
        }
    }

    private static bool Recoverable(Exception error) => error is not (OutOfMemoryException or OperationCanceledException);

    private sealed class SourceSlot(ITelemetrySource source)
    {
        public ITelemetrySource Source { get; } = source;
        public HashSet<string> Metrics { get; } = new(source.Descriptor.MetricIds, StringComparer.Ordinal);
        public TelemetrySourceState State { get; set; }
        public int Overruns { get; set; }
    }
}
