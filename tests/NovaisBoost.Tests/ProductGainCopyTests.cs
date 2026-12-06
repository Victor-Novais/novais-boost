using System.Text.Json;
using System.Text.RegularExpressions;

namespace NovaisBoost.Tests;

public sealed partial class ProductGainCopyTests
{
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    [GeneratedRegex(@"\b(?:gain|ganho|improv\w*|melhor\w*|increase\w*|aument\w*|boost)\b", RegexOptions.IgnoreCase)]
    private static partial Regex GainCue();

    [GeneratedRegex(@"\b(?:FPS|1\s*%\s*low)\b[^.!?]{0,35}(?:\+\s*\d|\b(?:more|mais|higher|melhor|increase|improv|ganho)\b[^.!?]{0,20}\d)", RegexOptions.IgnoreCase)]
    private static partial Regex MetricGainCue();

    [GeneratedRegex(@"(?<![\w.])[+-]?\d+(?:[.,]\d+)?\s*%", RegexOptions.IgnoreCase)]
    private static partial Regex Percent();

    [GeneratedRegex(@"(?:\r?\n|(?<=[.!?])\s+|<[^>]*>)")]
    private static partial Regex SegmentBoundary();

    [GeneratedRegex(@"\b(?:IC|CI)\s*(?:de\s*)?95\s*%|\b95\s*%\s*(?:IC|CI)\b", RegexOptions.IgnoreCase)]
    private static partial Regex ConfidenceInterval();

    [GeneratedRegex(@"\bmeasured\b.{0,60}\bon this PC\b|\bmedid[oa]\s+neste\s+PC\b", RegexOptions.IgnoreCase)]
    private static partial Regex LocalMeasurement();

    [GeneratedRegex(@"\b(?:community|coletiv[ao]|comunidade|classe de PC|hardware class)\b", RegexOptions.IgnoreCase)]
    private static partial Regex CommunityEvidence();

    [GeneratedRegex(@"\b(?:not measured on this PC|não medid[ao] neste PC)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RegexNotMeasured();

    [GeneratedRegex(@"\bN\s*(?:=|≥|>=)\s*(?:3[0-9]|[4-9][0-9]|[1-9][0-9]{2,})\b", RegexOptions.IgnoreCase)]
    private static partial Regex MinimumSamples();

    private static bool HasUnqualifiedGainPercentage(string text)
    {
        foreach (var segment in SegmentBoundary().Split(text))
        {
            foreach (Match match in Percent().Matches(segment))
            {
                var value = match.Value.TrimEnd('%').Trim();
                var before = segment[..match.Index];
                var after = segment[(match.Index + match.Length)..];
                if (Regex.IsMatch(after, @"^\s*low\b", RegexOptions.IgnoreCase))
                    continue;
                if (value is "95" && (Regex.IsMatch(before, @"(?:IC|CI)(?:\s+de)?\s*$", RegexOptions.IgnoreCase) ||
                    Regex.IsMatch(after, @"^\s*(?:IC|CI)\b", RegexOptions.IgnoreCase)))
                    continue;

                var context = (before.Length > 60 ? before[^60..] : before) + match.Value + after[..Math.Min(after.Length, 60)];
                if (!GainCue().IsMatch(context) && !MetricGainCue().IsMatch(context))
                    continue;

                if (LocalMeasurement().IsMatch(context))
                    continue;
                if (CommunityEvidence().IsMatch(context) && RegexNotMeasured().IsMatch(context) &&
                    MinimumSamples().IsMatch(context) && ConfidenceInterval().IsMatch(context))
                    continue;
                return true;
            }
        }
        return false;
    }

    [Fact]
    public void RejectsGainClaimsWithoutLocalMeasurementAndAllowsExplicitEvidence()
    {
        Assert.True(HasUnqualifiedGainPercentage("FPS gain: +12% after this tweak."));
        Assert.False(HasUnqualifiedGainPercentage("Ganho medido neste PC: +12% (IC 95%: +8% a +16%)."));
        Assert.False(HasUnqualifiedGainPercentage("Community estimate: +4% (N=30; 95% CI: +2% to +6%), not measured on this PC."));
        Assert.False(HasUnqualifiedGainPercentage("The 95% CI crosses zero; no proven gain."));
    }

    [Fact]
    public void ProductCopyContainsNoUnqualifiedGainPercentage()
    {
        var root = Root();
        var candidates = new List<(string Source, string Text)>
        {
            ("README.md", File.ReadAllText(Path.Combine(root, "README.md"))),
            ("docs/MANUAL.md", File.ReadAllText(Path.Combine(root, "docs", "MANUAL.md"))),
            ("docs/MANUAL.en.md", File.ReadAllText(Path.Combine(root, "docs", "MANUAL.en.md")))
        };

        foreach (var path in Directory.EnumerateFiles(Path.Combine(root, "data", "i18n"), "*.json"))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            foreach (var property in document.RootElement.EnumerateObject())
                if (property.Value.ValueKind == JsonValueKind.String)
                    candidates.Add(($"{Path.GetFileName(path)}:{property.Name}", property.Value.GetString()!));
        }

        var gui = Path.Combine(root, "src", "NovaisBoost.Gui");
        foreach (var path in Directory.EnumerateFiles(gui, "*.cs", SearchOption.AllDirectories))
        {
            var source = Path.GetRelativePath(root, path).Replace('\\', '/');
            foreach (Match match in Regex.Matches(File.ReadAllText(path), "\\\"(?:[^\\\"\\\\]|\\\\.)*\\\""))
            {
                try
                {
                    if (JsonSerializer.Deserialize<string>(match.Value) is { Length: > 0 } text)
                        candidates.Add(($"{source}:{match.Index}", text));
                }
                catch (JsonException)
                {
                    // Non-JSON C# string syntax does not participate in this copy check.
                }
            }
        }

        var violations = candidates.Where(candidate => HasUnqualifiedGainPercentage(candidate.Text))
            .Select(candidate => candidate.Source).ToArray();
        Assert.True(violations.Length == 0, string.Join("\n", violations));
    }
}
