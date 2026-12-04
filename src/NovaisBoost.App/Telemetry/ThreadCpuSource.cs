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

internal sealed class ForegroundThreadCpuReader : IThreadCpuReader
{
    private readonly Dictionary<int, TimeSpan> _previous = [];
    private int _processId;
    private string _processName = "foreground";
    private Stopwatch? _clock;
    private TimeSpan _lastWall;

    public bool Start()
    {
        if (!OperatingSystem.IsWindows())
            return false;
        var window = GetForegroundWindow();
        if (window == 0 || GetWindowThreadProcessId(window, out var processId) == 0 || processId == 0)
            return false;
        try
        {
            using var process = Process.GetProcessById((int)processId);
            _processId = (int)processId;
            _processName = process.ProcessName;
            _previous.Clear();
            foreach (ProcessThread thread in process.Threads)
                _previous[thread.Id] = thread.TotalProcessorTime;
            _clock = Stopwatch.StartNew();
            _lastWall = TimeSpan.Zero;
            return true;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return false;
        }
    }

    public IReadOnlyList<ThreadCpuReading> Read()
    {
        if (_clock is null)
            return [];
        try
        {
            using var process = Process.GetProcessById(_processId);
            var wall = _clock.Elapsed;
            var elapsed = wall - _lastWall;
            _lastWall = wall;
            if (elapsed <= TimeSpan.Zero)
                return [];
            var readings = new List<ThreadCpuReading>();
            foreach (ProcessThread thread in process.Threads)
            {
                var cpu = thread.TotalProcessorTime;
                if (_previous.TryGetValue(thread.Id, out var previous))
                    readings.Add(new(_processName, thread.Id, 100d * (cpu - previous).TotalMilliseconds / elapsed.TotalMilliseconds));
                _previous[thread.Id] = cpu;
            }
            return readings;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return [];
        }
    }

    public void Stop() => _clock = null;

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
}
