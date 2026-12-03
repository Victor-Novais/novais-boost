namespace NovaisBoost.Core;

public sealed record HistoricalFinding(string Id, string Title, Severity Severity, string Detail);

public sealed record DiagnosticHistoryEntry(DateTimeOffset CapturedAt, int Score, IReadOnlyList<HistoricalFinding> Findings)
{
    public static DiagnosticHistoryEntry From(DateTimeOffset capturedAt, DiagnosticReport report) =>
        new(capturedAt, report.Score, report.Findings.Select(finding => new HistoricalFinding(finding.Id, finding.Title, finding.Severity, finding.Detail)).ToArray());
}

public sealed record HistoricalFindingChange(HistoricalFinding Before, HistoricalFinding After);

public sealed record HealthScoreDiff(DateTimeOffset PreviousAt, int PreviousScore, int CurrentScore,
    IReadOnlyList<HistoricalFinding> Added, IReadOnlyList<HistoricalFinding> Removed, IReadOnlyList<HistoricalFindingChange> Changed)
{
    public int ScoreDelta => CurrentScore - PreviousScore;

    public static HealthScoreDiff Compare(DiagnosticHistoryEntry before, DiagnosticHistoryEntry after)
    {
        var added = new List<HistoricalFinding>();
        var removed = new List<HistoricalFinding>();
        var changed = new List<HistoricalFindingChange>();
        var ids = before.Findings.Select(finding => finding.Id).Union(after.Findings.Select(finding => finding.Id), StringComparer.Ordinal);
        foreach (var id in ids)
        {
            var old = before.Findings.Where(finding => finding.Id == id).ToList();
            var unmatched = after.Findings.Where(finding => finding.Id == id && !RemoveSame(old, finding)).ToArray();
            changed.AddRange(old.Zip(unmatched, (previous, current) => new HistoricalFindingChange(previous, current)));
            added.AddRange(unmatched.Skip(old.Count));
            removed.AddRange(old.Skip(unmatched.Length));
        }
        return new(before.CapturedAt, before.Score, after.Score, added, removed, changed);
    }

    // Details carry live readings (free bytes, temperatures), so only a new title or severity counts as a change.
    private static bool RemoveSame(List<HistoricalFinding> findings, HistoricalFinding finding)
    {
        var index = findings.FindIndex(old => old.Title == finding.Title && old.Severity == finding.Severity);
        if (index < 0)
            return false;
        findings.RemoveAt(index);
        return true;
    }
}
