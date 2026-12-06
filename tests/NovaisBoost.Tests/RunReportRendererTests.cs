using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class RunReportRendererTests
{
    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    public void MarkdownMatchesSnapshot(string language)
    {
        var markdown = RunReportRenderer.Markdown(RunReportTests.Sample(), language);
        AssertSnapshot($"run-report.{language}.md", markdown);
        Assert.Equal(12, markdown.Split("## ", StringSplitOptions.None).Length - 1);
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    public void HtmlMatchesSnapshotAndHasNoExternalResources(string language)
    {
        var html = RunReportRenderer.Html(RunReportTests.Sample(), language);
        AssertSnapshot($"run-report.{language}.html", html);
        Assert.StartsWith("<!doctype html>", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(" src=", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("http", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<style>", html);
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    public void LocalizedDatesUseStableSpacingAcrossPlatforms(string language)
    {
        var markdown = RunReportRenderer.Markdown(RunReportTests.Sample(), language);
        var html = RunReportRenderer.Html(RunReportTests.Sample(), language);

        Assert.DoesNotContain('\u00A0', markdown);
        Assert.DoesNotContain('\u202F', markdown);
        Assert.DoesNotContain('\u00A0', html);
        Assert.DoesNotContain('\u202F', html);
    }

    [Fact]
    public void HtmlEscapesReportValues()
    {
        var report = RunReportTests.Sample();
        report = report with { Identification = report.Identification with { PcName = "<script>alert(1)</script>" } };

        var html = RunReportRenderer.Html(report, "en-US");
        var markdown = RunReportRenderer.Markdown(report, "en-US");

        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.DoesNotContain("<script>", markdown, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", markdown);
    }

    private static void AssertSnapshot(string fileName, string actual)
    {
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName));
        Assert.Equal(expected.Replace("\r\n", "\n", StringComparison.Ordinal), actual.Replace("\r\n", "\n", StringComparison.Ordinal));
    }
}
