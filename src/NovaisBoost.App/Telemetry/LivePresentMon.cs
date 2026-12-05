using System.Diagnostics;
using System.Text;
using NovaisBoost.Core;

namespace NovaisBoost.App.Telemetry;

internal sealed record LiveFrameRateReading(string? Game, double? FramesPerSecond);
internal sealed record LiveProcessSnapshot(int ProcessId, string Name);

internal interface ILiveFrameRateSampler : IDisposable
{
    LiveFrameRateReading Sample();
}

internal interface ILiveProcessSnapshotSource
{
    IReadOnlyList<LiveProcessSnapshot> Snapshot();
}

internal interface ILiveCaptureProcess : IDisposable
{
    bool HasExited { get; }
    void Kill();
    bool WaitForExit(TimeSpan timeout);
}

internal interface ILiveCaptureProcessFactory
{
    ILiveCaptureProcess? Start(string executable, IReadOnlyList<string> arguments);
}

internal sealed class WindowsLiveProcessSnapshotSource : ILiveProcessSnapshotSource
{
    public IReadOnlyList<LiveProcessSnapshot> Snapshot()
    {
        Process[] active;
        try { active = Process.GetProcesses(); }
        catch (Exception error) when (Recoverable(error)) { return []; }

        var running = new List<LiveProcessSnapshot>(active.Length);
        try
        {
            foreach (var process in active)
                try
                {
                    running.Add(new(process.Id, process.ProcessName));
                }
                catch (Exception error) when (Recoverable(error)) { }
        }
        finally
        {
            foreach (var process in active)
                process.Dispose();
        }
        return running;
    }

    private static bool Recoverable(Exception error) => error is not OutOfMemoryException and not StackOverflowException;
}

internal sealed class WindowsLiveCaptureProcessFactory : ILiveCaptureProcessFactory
{
    public ILiveCaptureProcess? Start(string executable, IReadOnlyList<string> arguments)
    {
        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in arguments)
            info.ArgumentList.Add(argument);
        var process = Process.Start(info);
        if (process is null)
            return null;
        _ = process.StandardOutput.ReadToEndAsync();
        _ = process.StandardError.ReadToEndAsync();
        return new WindowsLiveCaptureProcess(process);
    }

    private sealed class WindowsLiveCaptureProcess(Process process) : ILiveCaptureProcess
    {
        public bool HasExited => process.HasExited;
        public void Kill() => process.Kill(entireProcessTree: true);
        public bool WaitForExit(TimeSpan timeout) => process.WaitForExit((int)timeout.TotalMilliseconds);
        public void Dispose() => process.Dispose();
    }
}

internal sealed class UnavailableFrameRateSampler : ILiveFrameRateSampler
{
    public LiveFrameRateReading Sample() => new(null, null);
    public void Dispose() { }
}

/// <summary>Runs an isolated, low-detail PresentMon session for a known game while it is active.</summary>
internal sealed class PresentMonLiveFrameRateSampler : ILiveFrameRateSampler
{
    private readonly string? _presentMon;
    private readonly (string Name, string Executable, string Game)[] _targets;
    private readonly IActionLog _log;
    private readonly TimeProvider _clock;
    private readonly ILiveProcessSnapshotSource _processes;
    private readonly ILiveCaptureProcessFactory _captureFactory;
    private ILiveCaptureProcess? _capture;
    private string? _captureDirectory;
    private string? _csvPath;
    private string? _header;
    private string _partialLine = "";
    private long _fileOffset;
    private long _lastSampleTimestamp;
    private bool _hasLastSample;
    private (int ProcessId, string Executable, string Game)? _target;
    private (int ProcessId, string Executable)? _failedTarget;
    private bool _disposed;

    public PresentMonLiveFrameRateSampler(string? presentMon, IReadOnlyList<GameDefinition> games, IActionLog log,
        TimeProvider? clock = null, ILiveProcessSnapshotSource? processes = null,
        ILiveCaptureProcessFactory? captureFactory = null)
    {
        _presentMon = presentMon;
        var processCatalog = new ProcessCatalog(DataCatalog.Processes());
        _targets = games.Where(game => !game.Id.Equals("obs", StringComparison.OrdinalIgnoreCase))
            .SelectMany(game => game.Executables.Select(executable =>
            {
                var fileName = Path.GetFileName(executable);
                return (Name: Path.GetFileNameWithoutExtension(fileName), Executable: fileName, Game: game.Name);
            }))
            .Where(target => !string.IsNullOrWhiteSpace(target.Name) &&
                processCatalog.Find(target.Name)?.Category != ProcessCategory.Streaming)
            .ToArray();
        _log = log;
        _clock = clock ?? TimeProvider.System;
        _processes = processes ?? new WindowsLiveProcessSnapshotSource();
        _captureFactory = captureFactory ?? new WindowsLiveCaptureProcessFactory();
    }

    public LiveFrameRateReading Sample()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var target = FindActiveGame();
        if (target is null)
        {
            StopCapture();
            _target = null;
            _failedTarget = null;
            return new(null, null);
        }

        if (_target != target)
        {
            StopCapture();
            _target = target;
            _failedTarget = null;
            StartCapture(target.Value);
            return new(target.Value.Game, null);
        }

        if (_capture is null)
            return new(target.Value.Game, null);
        if (_capture.HasExited)
        {
            _failedTarget = (target.Value.ProcessId, target.Value.Executable);
            StopCapture();
            _log.Warning(Strings.T("monitor.energySessionEnded"));
            return new(target.Value.Game, null);
        }

        var now = _clock.GetTimestamp();
        var elapsed = _hasLastSample ? _clock.GetElapsedTime(_lastSampleTimestamp, now) : TimeSpan.Zero;
        _lastSampleTimestamp = now;
        _hasLastSample = true;
        var frames = ReadNewFrames();
        if (elapsed <= TimeSpan.Zero || frames == 0)
            return new(target.Value.Game, null);
        var fps = frames / elapsed.TotalSeconds;
        return double.IsFinite(fps) && fps > 0 ? new(target.Value.Game, fps) : new(target.Value.Game, null);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        StopCapture();
    }

    private (int ProcessId, string Executable, string Game)? FindActiveGame()
    {
        IReadOnlyList<LiveProcessSnapshot> active;
        try { active = _processes.Snapshot(); }
        catch (Exception error) when (Recoverable(error)) { return null; }
        var running = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var process in active)
            if (!running.TryGetValue(process.Name, out var existing) || process.ProcessId < existing)
                running[process.Name] = process.ProcessId;
        foreach (var target in _targets)
            if (running.TryGetValue(target.Name, out var processId))
                return (processId, target.Executable, target.Game);
        return null;
    }

    private void StartCapture((int ProcessId, string Executable, string Game) target)
    {
        if (string.IsNullOrWhiteSpace(_presentMon) || _failedTarget == (target.ProcessId, target.Executable))
            return;
        try
        {
            _captureDirectory = Path.Combine(Path.GetTempPath(), "NOVAIS boost", "monitor-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_captureDirectory);
            _csvPath = Path.Combine(_captureDirectory, "frames.csv");
            var arguments = PresentMonTool.MonitorArguments(target.Executable, _csvPath,
                "NOVAIS-monitor-" + Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N"));
            _capture = _captureFactory.Start(_presentMon, arguments);
            if (_capture is null)
                throw new InvalidOperationException("PresentMon did not start.");
            _lastSampleTimestamp = _clock.GetTimestamp();
            _hasLastSample = true;
        }
        catch (Exception error) when (Recoverable(error))
        {
            _failedTarget = (target.ProcessId, target.Executable);
            StopCapture();
            _log.Warning(Strings.T("monitor.energyStartFailed", error.GetType().Name));
        }
    }

    private int ReadNewFrames()
    {
        if (_csvPath is null || !File.Exists(_csvPath))
            return 0;
        var lines = new List<string>();
        try
        {
            using var stream = new FileStream(_csvPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length < _fileOffset)
            {
                _fileOffset = 0;
                _header = null;
                _partialLine = "";
            }
            stream.Position = _fileOffset;
            using var contents = new MemoryStream();
            var buffer = new byte[16 * 1024];
            int read;
            while ((read = stream.Read(buffer)) > 0)
                contents.Write(buffer, 0, read);
            _fileOffset = stream.Position;
            if (contents.Length == 0)
                return 0;

            var text = _partialLine + Encoding.UTF8.GetString(contents.ToArray());
            var complete = text.Split('\n');
            _partialLine = complete[^1];
            foreach (var raw in complete[..^1])
            {
                var line = raw.TrimEnd('\r');
                if (_header is null)
                    _header = line.TrimStart('\uFEFF');
                else if (!string.IsNullOrWhiteSpace(line))
                    lines.Add(line);
            }
        }
        catch (Exception error) when (Recoverable(error))
        {
            return 0;
        }

        if (_header is null || lines.Count == 0)
            return 0;
        try
        {
            using var reader = new StringReader(_header + "\n" + string.Join('\n', lines));
            return FrameAnalysis.ReadPresentMonFrames(reader).Count;
        }
        catch (Exception error) when (Recoverable(error))
        {
            return 0;
        }
    }

    private void StopCapture()
    {
        var capture = _capture;
        _capture = null;
        if (capture is not null)
        {
            try
            {
                if (!capture.HasExited)
                {
                    capture.Kill();
                    capture.WaitForExit(TimeSpan.FromMilliseconds(1500));
                }
            }
            catch (Exception error) when (Recoverable(error)) { }
            finally { capture.Dispose(); }
        }
        if (_csvPath is { } csv)
            try { File.Delete(csv); } catch (Exception error) when (Recoverable(error)) { }
        if (_captureDirectory is { } directory)
            try { Directory.Delete(directory); } catch (Exception error) when (Recoverable(error)) { }
        _captureDirectory = null;
        _csvPath = null;
        _header = null;
        _partialLine = "";
        _fileOffset = 0;
        _hasLastSample = false;
    }

    private static bool Recoverable(Exception error) => error is not OutOfMemoryException and not StackOverflowException;
}
