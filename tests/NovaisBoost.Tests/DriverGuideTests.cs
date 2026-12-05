using NovaisBoost.Core;

namespace NovaisBoost.Tests;

[Collection(LanguageSensitiveTests.Name)]
public sealed class DriverGuideTests
{
    private static readonly OsInfo Desktop = new("Windows 11 Pro", "26200", "25H2", TimeSpan.Zero, FormFactor.Desktop, false);

    [Theory]
    [InlineData("NVIDIA GeForce RTX 4070", "32.0.16.2147", 0)]
    [InlineData("NVIDIA GeForce RTX 4070", "32.0.16.2140", -1)]
    [InlineData("AMD Radeon RX 9070 XT", "32.0.21045.29003", 0)]
    [InlineData("AMD Radeon RX 9070 XT", "32.0.21045.30010", 1)]
    [InlineData("Intel Arc B580", "32.0.101.9175", 0)]
    [InlineData("Intel Arc A750", "32.0.101.9175", null)]
    [InlineData("Intel Arc B580", null, null)]
    [InlineData("Intel Arc B580", "??", null)]
    [InlineData("NVIDIA GeForce RTX 4070", "32.0.16.99999", null)]
    public void ComparesOnlyKnownCompatibleDriverVersions(string model, string? driver, int? expected)
    {
        var advice = Assert.IsType<DriverAdvice>(DriverGuides.For(new(model, driver, null, null, null), Desktop, DataCatalog.DriverReleases()));
        Assert.Equal(expected, advice.Comparison);
        Assert.Equal(Uri.UriSchemeHttps, advice.Reference.Source.Scheme);
        Assert.Equal(Uri.UriSchemeHttps, advice.Reference.Downloads.Scheme);
        Assert.Equal(Uri.UriSchemeHttps, advice.Reference.Install.Scheme);
    }

    [Theory]
    [InlineData(FormFactor.Laptop, "26200")]
    [InlineData(FormFactor.Unknown, "26200")]
    [InlineData(FormFactor.Desktop, "19045")]
    public void NeedsManufacturerConfirmationOnMobileOrUnsupportedWindows(FormFactor form, string build)
    {
        var advice = DriverGuides.For(new("NVIDIA GeForce RTX 4070", "32.0.16.2147", null, null, null),
            Desktop with { FormFactor = form, Build = build }, DataCatalog.DriverReleases());
        Assert.Null(Assert.IsType<DriverAdvice>(advice).Comparison);
    }

    [Fact]
    public void DriverHintsHaveDistinctSourceAndTranslationKeys()
    {
        var hints = DataCatalog.DriverHints();
        Assert.True(hints.Count >= 30);
        Assert.Equal(hints.Count, hints.Select(hint => hint.Prefix).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(hints, hint =>
        {
            Assert.Equal(Uri.UriSchemeHttps, hint.Source.Scheme);
            Assert.Equal(hint, KernelLatencyAnalysis.FindHint(hint.Prefix + ".SYS"));
            Assert.All(Strings.Languages, language => Assert.NotEqual(hint.Text, Strings.In(language, hint.Text)));
        });
    }
}
