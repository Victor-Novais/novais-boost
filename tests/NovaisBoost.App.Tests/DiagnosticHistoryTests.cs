using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class DiagnosticHistoryTests
{
    [Fact]
    public void HealthScoreDiffListsChanges()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var first = new DiagnosticReport(64, [Finding("removed", "a"), Finding("changed", "b"), Finding("changed", "same")]);
            var second = new DiagnosticReport(56, [Finding("added", "c"), Finding("changed", "same"), Finding("changed", "d")]);
            var log = new NullLog();
            Assert.Null(DiagnosticHistoryStore.Record(dir.FullName, DateTimeOffset.UnixEpoch, first, log).Changes);
            var path = Path.Combine(dir.FullName, "history.jsonl");
            File.AppendAllText(path, "{truncated");
            var changes = DiagnosticHistoryStore.Record(dir.FullName, DateTimeOffset.UnixEpoch.AddDays(1), second, log).Changes!;
            Assert.Equal(-8, changes.ScoreDelta);
            Assert.Equal("added", Assert.Single(changes.Added).Id);
            Assert.Equal("removed", Assert.Single(changes.Removed).Id);
            Assert.Equal("d", Assert.Single(changes.Changed).After.Title);
            Assert.Equal(0, DiagnosticHistoryStore.Record(dir.FullName, DateTimeOffset.UnixEpoch.AddDays(2), second, log).Changes!.ScoreDelta);
        }
        finally { dir.Delete(recursive: true); }
    }

    private static Finding Finding(string id, string title) => new(id, Severity.Info, title, "detail", "advice");
}
