namespace NovaisBoost.Core;

/// <summary>Matches application crash events to detected games without guessing across duplicate executable names.</summary>
public static class GameCrashMatcher
{
    public static IReadOnlyList<GameCrashEvent> ForGames(IReadOnlyList<GameInstall> games,
        IEnumerable<GameCrashEvent> crashes, DateTimeOffset now, int days)
    {
        var start = now.AddDays(-Math.Clamp(days, 1, 365));
        var distinctGames = games.Where(game => !string.IsNullOrWhiteSpace(game.Path))
            .DistinctBy(game => NormalizePath(game.Path), StringComparer.OrdinalIgnoreCase).ToArray();
        return crashes.Where(crash => crash.Timestamp >= start && crash.Timestamp <= now.AddMinutes(5))
            .Where(crash => Match(distinctGames, crash) is not null).ToArray();
    }

    public static IReadOnlyList<GameCrashSummary> Summarize(IReadOnlyList<GameInstall> games,
        IEnumerable<GameCrashEvent> crashes, DateTimeOffset now, int days)
    {
        var distinctGames = games.Where(game => !string.IsNullOrWhiteSpace(game.Path))
            .DistinctBy(game => NormalizePath(game.Path), StringComparer.OrdinalIgnoreCase).ToArray();
        var matched = new Dictionary<string, List<GameCrashEvent>>(StringComparer.OrdinalIgnoreCase);

        foreach (var crash in ForGames(distinctGames, crashes, now, days))
        {
            var game = Match(distinctGames, crash);
            if (game is null)
                continue;
            var key = NormalizePath(game.Path);
            if (!matched.TryGetValue(key, out var entries))
                matched[key] = entries = [];
            entries.Add(crash);
        }

        return distinctGames.Where(game => matched.ContainsKey(NormalizePath(game.Path)))
            .Select(game =>
            {
                var entries = matched[NormalizePath(game.Path)];
                return new GameCrashSummary(game.Name, game.Path, entries.Count, entries.Max(entry => entry.Timestamp));
            }).ToArray();
    }

    private static GameInstall? Match(IReadOnlyList<GameInstall> games, GameCrashEvent crash)
    {
        if (HasDirectory(crash.ExecutablePath))
        {
            var path = NormalizePath(crash.ExecutablePath!);
            return games.SingleOrDefault(game => string.Equals(NormalizePath(game.Path), path, StringComparison.OrdinalIgnoreCase));
        }

        var name = FileName(crash.ExecutableName) ?? FileName(crash.ExecutablePath);
        if (name is null)
            return null;
        var candidates = games.Where(game => string.Equals(FileName(game.Path), name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        return candidates.Length == 1 ? candidates[0] : null;
    }

    private static bool HasDirectory(string? path) => path?.IndexOfAny(['\\', '/']) >= 0;
    private static string NormalizePath(string path) => path.Replace('/', '\\').Trim().TrimEnd('\\');
    private static string? FileName(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;
        var index = path.LastIndexOfAny(['\\', '/']);
        return path[(index + 1)..].Trim();
    }
}
