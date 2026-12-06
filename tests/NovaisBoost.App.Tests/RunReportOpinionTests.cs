using System.Text;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class RunReportOpinionTests
{
    [Fact]
    public void RatingCanBeSkippedByPressingEnter()
    {
        var opinion = RunReportOpinion.Ask(new StringReader("\n"), new StringWriter());

        Assert.Null(opinion.Rating);
        Assert.Null(opinion.Comment);
    }

    [Fact]
    public void RatingIsValidatedAndCommentIsLimitedToFiveHundredUnicodeCharacters()
    {
        var input = new StringReader($"0\n5\n{string.Concat(Enumerable.Repeat("🙂", 501))}\n");
        var output = new StringWriter();

        var opinion = RunReportOpinion.Ask(input, output);

        Assert.Equal(5, opinion.Rating);
        Assert.Equal(500, opinion.Comment!.EnumerateRunes().Count());
        Assert.Contains(Strings.T("runReport.opinion.ratingInvalid"), output.ToString());
        Assert.Contains(Strings.T("runReport.opinion.commentTruncated", 500), output.ToString());
    }

    [Fact]
    public void AppliedMenuRunStoresTheOptionalOpinionInTheReport()
    {
        using var fixture = new MenuFixture();
        var tweak = MenuFixture.Tweak("opinion-fixture", "Ajuste com opinião");
        var app = fixture.Create([tweak]);

        ConsoleReviewTests.Draw(ui => ui.ReviewAndApply([tweak]), app, "A\nS\n5\nA resposta ficou mais fluida.\n");

        var path = Assert.Single(Directory.GetFiles(Path.Combine(fixture.Directory, "relatorios"), "*.json"));
        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
        var opinion = document.RootElement.GetProperty("testerOpinion");
        Assert.Equal(5, opinion.GetProperty("rating").GetInt32());
        Assert.Equal("A resposta ficou mais fluida.", opinion.GetProperty("comment").GetString());
        Assert.Equal(["restore-point", "write:opinion-fixture"], fixture.Events);
    }
}
