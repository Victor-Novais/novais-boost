using System.Text;
using System.Text.Json;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal static class DiagnosticHistoryStore
{
    private static readonly JsonSerializerOptions LineJson = new(ReportStore.Json) { WriteIndented = false };

    public static string UserReportsDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NOVAIS boost", "reports");

    public static DiagnosticReport Record(string directory, DateTimeOffset capturedAt, DiagnosticReport report, IActionLog log)
    {
        var current = DiagnosticHistoryEntry.From(capturedAt, report);
        DiagnosticHistoryEntry? previous = null;
        try
        {
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "history.jsonl");
            using var stream = File.Open(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            using (var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true))
            {
                while (reader.ReadLine() is { } line)
                {
                    try
                    {
                        if (JsonSerializer.Deserialize<DiagnosticHistoryEntry>(line, LineJson) is { Score: >= 0 and <= 100, Findings: not null } entry &&
                            entry.Findings.All(finding => finding?.Id is not null))
                            previous = entry;
                    }
                    catch (JsonException) { /* Ignore an invalid entry and continue with the last available state. */ }
                }
            }
            if (stream.Length > 0)
            {
                stream.Position = stream.Length - 1;
                if (stream.ReadByte() != '\n')
                    stream.WriteByte((byte)'\n');
            }
            using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
            writer.WriteLine(JsonSerializer.Serialize(current, LineJson));
            log.Info(Strings.T("history.saved"));
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException)
        {
            log.Warning(Strings.T("history.unavailable", error.Message));
        }
        return previous is null ? report : report with { Changes = HealthScoreDiff.Compare(previous, current) };
    }
}
