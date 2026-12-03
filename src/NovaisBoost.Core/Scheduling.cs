namespace NovaisBoost.Core;

/// <summary>
/// F35.8: how long threads wait between becoming ready and running (LT-12, CP-18), and how often a thread resumes on a
/// different logical processor than last time (CP-17). From ETW Dispatcher/ReadyThread and CSwitch events.
/// </summary>
/// <param name="ReadyToRunP50Microseconds">Median delay between ReadyThread and the CSwitch that runs the thread.</param>
public sealed record SchedulingReport(TimeSpan Duration, long ContextSwitches, long ReadyToRunSamples,
    double ReadyToRunMeanMicroseconds, double ReadyToRunP50Microseconds, double ReadyToRunP99Microseconds, double ReadyToRunMaxMicroseconds,
    long Migrations, double MigrationsPerSecond);

/// <summary>
/// Streams scheduler events with bounded memory: one entry per live thread and a fixed-size reservoir of delays
/// (algorithm R, fixed seed so a replay gives the same report).
/// </summary>
public sealed class SchedulingAccumulator(int reservoirSize = 200_000)
{
    private readonly Dictionary<int, double> _readyAt = [];
    private readonly Dictionary<int, int> _lastProcessor = [];
    private readonly double[] _reservoir = new double[reservoirSize];
    private readonly Random _random = new(35_008);
    private long _samples, _switches, _migrations;
    private double _sum, _max;

    /// <param name="timestampMicroseconds">Event time on one monotonic clock.</param>
    public void Ready(int threadId, double timestampMicroseconds)
    {
        if (threadId > 0 && double.IsFinite(timestampMicroseconds))
            _readyAt[threadId] = timestampMicroseconds;
    }

    public void Switch(int newThreadId, int processor, double timestampMicroseconds)
    {
        if (newThreadId <= 0 || !double.IsFinite(timestampMicroseconds))
            return;
        _switches++;
        if (_lastProcessor.TryGetValue(newThreadId, out var last) && last != processor)
            _migrations++;
        _lastProcessor[newThreadId] = processor;
        if (!_readyAt.Remove(newThreadId, out var ready) || timestampMicroseconds < ready)
            return;
        var delay = timestampMicroseconds - ready;
        _sum += delay;
        _max = Math.Max(_max, delay);
        if (_samples < _reservoir.Length)
            _reservoir[_samples] = delay;
        else if (_random.NextInt64(_samples + 1) is var slot && slot < _reservoir.Length)
            _reservoir[slot] = delay;
        _samples++;
    }

    public SchedulingReport? Build(TimeSpan duration)
    {
        if (_samples == 0 || duration <= TimeSpan.Zero)
            return null;
        var sorted = _reservoir.Take((int)Math.Min(_samples, _reservoir.Length)).Order().ToArray();
        return new SchedulingReport(duration, _switches, _samples, _sum / _samples, FrameAnalysis.Percentile(sorted, 0.5),
            FrameAnalysis.Percentile(sorted, 0.99), _max, _migrations, _migrations / duration.TotalSeconds);
    }
}
