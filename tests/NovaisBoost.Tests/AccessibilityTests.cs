using NovaisBoost.Core;

namespace NovaisBoost.Tests;

[Collection(LanguageSensitiveTests.Name)]
public sealed class AccessibilityTests
{
    [Fact]
    public void EveryStateHasAWordAndADistinctGlyphSoColorIsNeverTheOnlySignal()
    {
        Severity?[] states = [null, Severity.Info, Severity.Warning, Severity.Critical];
        var marks = states.Select(Accessibility.Mark).ToArray();
        Assert.Equal(4, marks.Distinct().Count());
        Assert.Equal(4, marks.Select(mark => mark[0]).Distinct().Count());
        Assert.All(states, state => Assert.False(string.IsNullOrWhiteSpace(Accessibility.Label(state))));
        foreach (var language in Strings.Languages)
            foreach (var key in new[] { "a11y.ok", "a11y.critical", "a11y.warning", "a11y.info", "a11y.better", "a11y.worse" })
                Assert.NotEqual(key, Strings.In(language, key));
    }

    [Fact]
    public void EveryWindowScreenHasALocalizedAccessibleName()
    {
        foreach (var screen in GuiScreens.All)
        {
            foreach (var language in Strings.Languages)
            {
                var name = Strings.In(language, screen.MenuKey);
                Assert.False(string.IsNullOrWhiteSpace(name), screen.Id);
                Assert.NotEqual(screen.MenuKey, name);
            }
        }
    }

    [Theory]
    [InlineData(100, null)]
    [InlineData(80, null)]
    [InlineData(79, Severity.Warning)]
    [InlineData(60, Severity.Warning)]
    [InlineData(59, Severity.Critical)]
    [InlineData(0, Severity.Critical)]
    public void ScoreBandsMatchTheColorsOfTheDiagnosticBar(int score, Severity? expected) => Assert.Equal(expected, Accessibility.ScoreBand(score));

    [Fact]
    public void ChangeDirectionHasAnArrowAndAWord()
    {
        Assert.StartsWith("▲ ", Accessibility.Direction(true), StringComparison.Ordinal);
        Assert.StartsWith("▼ ", Accessibility.Direction(false), StringComparison.Ordinal);
        Assert.NotEqual(Accessibility.Direction(true), Accessibility.Direction(false));
    }
}
