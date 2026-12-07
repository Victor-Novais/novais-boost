using System.Text.Json;
using System.Text.RegularExpressions;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed partial class I18nAndPromotionTests
{
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    private static Dictionary<string, string> Load(string language) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(Root(), "data", "i18n", language + ".json")))!;

    [GeneratedRegex(@"\{\d+(?::[^}]*)?\}")]
    private static partial Regex Placeholder();

    private static string[] Placeholders(string text) =>
        [.. Placeholder().Matches(text).Select(match => match.Value.Split(':')[0].Trim('{', '}')).Distinct().Order(StringComparer.Ordinal)];

    [Fact]
    public void BothLanguagesHaveTheSameKeysAndTheSamePlaceholders()
    {
        var portuguese = Load("pt-BR");
        var english = Load("en-US");
        Assert.Empty(portuguese.Keys.Except(english.Keys, StringComparer.Ordinal));
        Assert.Empty(english.Keys.Except(portuguese.Keys, StringComparer.Ordinal));
        foreach (var (key, text) in portuguese)
        {
            Assert.False(string.IsNullOrWhiteSpace(english[key]), key);
            Assert.True(Placeholders(text).SequenceEqual(Placeholders(english[key])), $"{key}: placeholders differ between languages");
        }
    }

    [Fact]
    public async Task LanguageOverridesStayIsolatedAcrossParallelExecutionFlows()
    {
        using var release = new ManualResetEventSlim();
        var portuguese = Task.Run(() =>
        {
            Strings.Use(Strings.Portuguese);
            release.Wait();
            return Strings.Language;
        });
        var english = Task.Run(() =>
        {
            Strings.Use(Strings.English);
            release.Set();
            return Strings.Language;
        });

        Assert.Equal(new[] { Strings.Portuguese, Strings.English }, await Task.WhenAll(portuguese, english));
    }

    [Fact]
    public void LongEnglishTextsAreTranslatedExceptNamesAndKnownTechnicalTerms()
    {
        var portuguese = Load("pt-BR");
        var english = Load("en-US");
        // Proper names, product names and acronyms that read the same in both languages.
        string[] sameInBoth = ["bios.guide.rebar", "bios.guide.above4g", "bios.guide.pbo", "menu.guardian", "managed.entra",
            "profile.cpu.zen1_3.name", "profile.cpu.amd_ai300.name", "profile.cpu.snapdragon_x.name"];
        var untranslated = portuguese.Where(pair => pair.Value.Length > 12 && pair.Value.Contains(' ', StringComparison.Ordinal) && english[pair.Key] == pair.Value)
            .Select(pair => pair.Key).Except(sameInBoth, StringComparer.Ordinal).ToArray();
        Assert.Empty(untranslated);
    }

    [Fact]
    public void ReviewFileForTheEnglishReviewerListsEveryKey()
    {
        var review = File.ReadAllText(Path.Combine(Root(), "docs", "REVISAO_EN.md"));
        var keys = Load("en-US").Keys;
        Assert.All(keys, key => Assert.Contains($"`{key}`", review, StringComparison.Ordinal));
    }

    [Fact]
    public void CommunityPromotionNeedsThirtyResultsAnIntervalAboveZeroAndNoWorseRun()
    {
        Assert.True(Community.IsProven(new("t", 30, 3, 1, 5)));
        Assert.False(Community.IsProven(new("t", 29, 3, 1, 5)));
        Assert.False(Community.IsProven(new("t", 30, 3, 0, 5)));
        Assert.False(Community.IsProven(new("t", 80, 3, 1, 5, Worse: 1)));
        var parsed = Community.ParseEvidence("""[ { "tweak": "t", "samples": 40, "onePercentLowChange": 2, "ciLowPercent": 1, "ciHighPercent": 3, "worse": 2 } ]""");
        Assert.Equal(2, Assert.Single(parsed).Worse);
        Assert.False(Community.IsProven(parsed[0]));
        Assert.Equal(0, Community.ParseEvidence("""[ { "tweak": "t", "samples": 40, "onePercentLowChange": 2, "ciLowPercent": 1, "ciHighPercent": 3 } ]""")[0].Worse);
    }
}
