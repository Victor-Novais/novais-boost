namespace NovaisBoost.Core;

public sealed record GameThreadSaturationGame(string Game, int ThreadId, double CpuPercent, int CompletedSlices);

public sealed record GameThreadSaturationReport(TimeSpan Duration, IReadOnlyList<GameThreadSaturationGame> Games,
    IReadOnlyList<Finding> Findings);

/// <summary>
/// Estimates the observed CPU share of the busiest known game thread from CSwitch-in/out timestamps. It does not
/// identify the game's logical main thread; partial run slices at the trace boundaries are intentionally omitted.
/// </summary>
public sealed class GameThreadSaturationAccumulator
{
    public const double SaturatedAbovePercent = 90;
    private readonly Dictionary<string, string> _gamesByExecutable;
    private readonly Dictionary<int, ThreadState> _threads = [];

    public GameThreadSaturationAccumulator(IEnumerable<GameDefinition> games)
    {
        ArgumentNullException.ThrowIfNull(games);
        _gamesByExecutable = games.Where(game => !game.Id.Equals("obs", StringComparison.OrdinalIgnoreCase))
            .SelectMany(game => game.Executables.Select(executable => (Executable: Normalize(executable), game.Name)))
            .Where(entry => entry.Executable.Length > 0)
            .GroupBy(entry => entry.Executable, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Name, StringComparer.OrdinalIgnoreCase);
    }

    public void Add(KernelEvent item)
    {
        if (item.Kind != KernelEventKind.ContextSwitch || !double.IsFinite(item.TimestampMicroseconds) || item.TimestampMicroseconds < 0)
            return;

        if (item.OldThreadId > 0 && _threads.TryGetValue(item.OldThreadId, out var outgoing) &&
            (item.OldProcessId == 0 || outgoing.ProcessId == 0 || outgoing.ProcessId == item.OldProcessId))
        {
            if (outgoing.RunningSince is { } since && item.TimestampMicroseconds >= since)
            {
                var elapsed = item.TimestampMicroseconds - since;
                if (elapsed > 0)
                {
                    outgoing.RuntimeMicroseconds += elapsed;
                    outgoing.CompletedSlices++;
                }
            }
            outgoing.RunningSince = null;
            if (item.OldThreadTerminated)
                _threads.Remove(item.OldThreadId);
        }

        if (item.ThreadId <= 0 || item.ProcessId < 0 || string.IsNullOrWhiteSpace(item.ProcessName))
            return;
        var executable = Normalize(item.ProcessName);
        if (!_gamesByExecutable.TryGetValue(executable, out var game))
            return;

        if (!_threads.TryGetValue(item.ThreadId, out var incoming) ||
            incoming.ProcessId != item.ProcessId || !incoming.Game.Equals(game, StringComparison.OrdinalIgnoreCase))
            _threads[item.ThreadId] = incoming = new ThreadState(item.ProcessId, game, item.ThreadId);
        incoming.RunningSince = item.TimestampMicroseconds;
    }

    public GameThreadSaturationReport Build(TimeSpan duration)
    {
        var durationMicroseconds = duration.TotalMilliseconds * 1000;
        if (!double.IsFinite(durationMicroseconds) || durationMicroseconds <= 0)
            return new GameThreadSaturationReport(duration, [], []);

        var games = _threads.Values.Where(thread => thread.CompletedSlices > 0)
            .GroupBy(thread => thread.Game, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.Select(thread => new GameThreadSaturationGame(
                    group.Key, thread.ThreadId, Math.Clamp(thread.RuntimeMicroseconds / durationMicroseconds * 100, 0, 100), thread.CompletedSlices))
                .MaxBy(thread => thread.CpuPercent)!)
            .OrderByDescending(thread => thread.CpuPercent)
            .ToArray();
        var findings = games.Where(game => game.CpuPercent > SaturatedAbovePercent)
            .Select(game => new Finding("game-thread-limit", Severity.Warning,
                Strings.T("kernel.threadSaturationTitle", game.Game),
                Strings.T("kernel.threadSaturationDetail", game.CpuPercent, game.CompletedSlices),
                Strings.T("kernel.threadSaturationAdvice"), "Windows ETW CSwitch-in/out timestamps"))
            .ToArray();
        return new GameThreadSaturationReport(duration, games, findings);
    }

    private static string Normalize(string executable) => WindowsPath.GetFileNameWithoutExtension(executable.Trim().Trim('"'));

    private sealed class ThreadState(int processId, string game, int threadId)
    {
        public int ProcessId { get; } = processId;
        public string Game { get; } = game;
        public int ThreadId { get; } = threadId;
        public double? RunningSince { get; set; }
        public double RuntimeMicroseconds { get; set; }
        public int CompletedSlices { get; set; }
    }
}
