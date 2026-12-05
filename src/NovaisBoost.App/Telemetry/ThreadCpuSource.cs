using System.Diagnostics;
using System.Runtime.InteropServices;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

internal sealed record ThreadCpuReading(string Process, int ThreadId, double Percent);

internal interface IThreadCpuReader
{
    bool Start();
    IReadOnlyList<ThreadCpuReading> Read();
    void Stop();
}

/// <summary>Top foreground-process threads by CPU time. It never opens or modifies the game process.</summary>
internal sealed class GameThreadSource(IThreadCpuReader? reader = null) : ITelemetrySource
{
    public static readonly TelemetrySourceDescriptor Description = new("game-threads", ["CP-03"],
        new(TimeSpan.FromMilliseconds(8), TimeSpan.FromMilliseconds(2)));
    private readonly IThreadCpuReader _reader = reader ?? new ForegroundThreadCpuReader();

    public TelemetrySourceDescriptor Descriptor => Description;
    public bool Start() => _reader.Start();

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp) => _reader.Read()
        .Where(reading => reading.Percent >= 0 && double.IsFinite(reading.Percent))
        .OrderByDescending(reading => reading.Percent)
        .Take(8)
        .Select(reading => new MetricSample("CP-03", timestamp, reading.Percent, "ProcessThread.TotalProcessorTime / elapsed wall time",
            MetricQuality.Measured, $"{reading.Process}/{reading.ThreadId}"));

    public void Stop() => _reader.Stop();
}

internal sealed record ProcessThreadTimes(int Id, string Name, DateTime StartedAt, IReadOnlyDictionary<int, TimeSpan> Threads);

internal sealed class ForegroundThreadCpuReader(Func<int?, ProcessThreadTimes?>? read = null, TimeProvider? clock = null) : IThreadCpuReader
{
    private readonly Func<int?, ProcessThreadTimes?> _read = read ?? ReadWindows;
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private ProcessThreadTimes? _previous;
    private long _lastWall;

    public bool Start()
    {
        _previous = _read(null);
        _lastWall = _clock.GetTimestamp();
        return _previous is not null;
    }

    public IReadOnlyList<ThreadCpuReading> Read()
    {
        if (_previous is not { } previous)
            return [];

        var now = _clock.GetTimestamp();
        var elapsed = _clock.GetElapsedTime(_lastWall, now);
        if (elapsed <= TimeSpan.Zero)
            return [];

        var process = _read(previous.Id);
        if (process is null)
            return [];
        if (process.Id != previous.Id || process.StartedAt != previous.StartedAt)
        {
            Stop();
            return [];
        }

        var readings = new List<ThreadCpuReading>();
        foreach (var (id, cpu) in process.Threads)
            if (previous.Threads.TryGetValue(id, out var lastCpu) && cpu >= lastCpu)
                readings.Add(new(process.Name, id, 100d * (cpu - lastCpu).TotalMilliseconds / elapsed.TotalMilliseconds));
        _previous = process;
        _lastWall = now;
        return readings;
    }

    public void Stop() => _previous = null;

    private static ProcessThreadTimes? ReadWindows(int? id)
    {
        if (!OperatingSystem.IsWindows())
            return null;
        if (id is null)
        {
            var window = GetForegroundWindow();
            if (window == 0 || GetWindowThreadProcessId(window, out var processId) == 0 || processId == 0)
                return null;
            id = (int)processId;
        }
        try
        {
            using var process = Process.GetProcessById(id.Value);
            var threads = new Dictionary<int, TimeSpan>();
            foreach (ProcessThread thread in process.Threads)
                using (thread)
                    threads.Add(thread.Id, thread.TotalProcessorTime);
            return new ProcessThreadTimes(process.Id, process.ProcessName, process.StartTime, threads);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return null;
        }
    }

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
}
