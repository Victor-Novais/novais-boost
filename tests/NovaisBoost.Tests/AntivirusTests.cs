using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class AntivirusTests
{
    private static Finding[] Findings(params string[]? products)
    {
        var pc = DiagnosticsTests.HealthyPc();
        return Diagnostics.Evaluate(pc with { Flags = pc.Flags with { Antivirus = products } }, DiagnosticsTests.Today).Findings.ToArray();
    }

    [Fact]
    public void ThirdPartyAntivirusIsAnInfoFindingThatNamesTheProduct()
    {
        var finding = Assert.Single(Findings("Microsoft Defender Antivirus", "ESET Security"));
        Assert.Equal("third-party-antivirus", finding.Id);
        Assert.Equal(Severity.Info, finding.Severity);
        Assert.Contains("ESET Security", finding.Title, StringComparison.Ordinal);
        Assert.DoesNotContain("Defender", finding.Title, StringComparison.Ordinal);
        Assert.Equal(FindingCategory.Software, finding.Category);
    }

    [Fact]
    public void DefenderOnlyUnreadOrBlankListsProduceNoFinding()
    {
        Assert.Empty(Findings("Windows Defender", "Microsoft Defender Antivirus"));
        Assert.Empty(Findings(null));
        Assert.Empty(Findings(" ", ""));
    }

    [Fact]
    public void AdviceNeverSuggestsTurningTheAntivirusOff()
    {
        Assert.Contains("Nunca desligue", Strings.In(Strings.Portuguese, "antivirus.advice"), StringComparison.Ordinal);
        Assert.Contains("Never turn the antivirus off", Strings.In(Strings.English, "antivirus.advice"), StringComparison.Ordinal);
    }
}
