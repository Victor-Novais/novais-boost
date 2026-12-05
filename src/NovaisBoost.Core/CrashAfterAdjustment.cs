namespace NovaisBoost.Core;

/// <summary>A review-only suggestion based on a game crash occurring after the latest backed-up tweak group.</summary>
public sealed record CrashAfterAdjustmentSuggestion(string Category, IReadOnlyList<string> TweakIds,
    IReadOnlyList<string> TweakNames, DateTimeOffset AppliedAt, DateTimeOffset CrashAt);

public static class CrashAfterAdjustment
{
    public static CrashAfterAdjustmentSuggestion? Find(SnapshotInfo? snapshot, IEnumerable<TweakDefinition> tweaks,
        IEnumerable<GameCrashEvent> crashes, DateTimeOffset snapshotUpdatedAt)
    {
        if (snapshot is null || snapshot.Pending || snapshot.TweakIds.Count == 0)
            return null;

        var byId = tweaks.ToDictionary(tweak => tweak.Id, StringComparer.Ordinal);
        if (!byId.TryGetValue(snapshot.TweakIds[^1], out var latest))
            return null;

        var group = new List<TweakDefinition>();
        foreach (var id in snapshot.TweakIds.Reverse())
        {
            if (!byId.TryGetValue(id, out var tweak) || !string.Equals(tweak.Category, latest.Category, StringComparison.Ordinal))
                break;
            group.Add(tweak);
        }
        if (group.Count == 0)
            return null;

        var crash = crashes.Where(item => item.Timestamp > snapshotUpdatedAt)
            .OrderBy(item => item.Timestamp).LastOrDefault();
        return crash is null ? null : new CrashAfterAdjustmentSuggestion(latest.Category,
            group.Select(tweak => tweak.Id).ToArray(), group.Select(tweak => tweak.DisplayName).ToArray(), snapshotUpdatedAt, crash.Timestamp);
    }
}
