using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

[Collection(LanguageSensitiveTests.Name)]
public sealed class ExplainTests
{
    private static readonly IReadOnlyList<TweakDefinition> Tweaks = TweakCatalog.LoadEmbedded();
    private static readonly IReadOnlyList<TweakDefinition> Repairs = Core.Repairs.All("26200");
    private static readonly MetricCatalog Catalog = MetricCatalog.LoadEmbedded();

    private static Explanation? Find(string id, LocalEvidence? local = null) => Explainer.Find(id, Tweaks, Repairs, Catalog, local);

    [Fact]
    public void EveryTweakRepairAndMetricCanBeExplained()
    {
        var ids = Explainer.AllIds(Tweaks, Repairs, Catalog);
        Assert.Equal(Tweaks.Count + Repairs.Count + Catalog.Entries.Count + 1, ids.Count);
        Assert.Equal(ids.Count, ids.Select(item => item.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var (id, kind) in ids)
        {
            var explanation = Find(id);
            Assert.NotNull(explanation);
            Assert.Equal(kind, explanation!.Kind);
            Assert.False(string.IsNullOrWhiteSpace(explanation.Name), id);
            Assert.False(string.IsNullOrWhiteSpace(explanation.Description), id);
            Assert.False(string.IsNullOrWhiteSpace(explanation.Reversal), id);
            if (kind == ExplanationKind.Guide)
                Assert.Empty(explanation.Touches);
            else
                Assert.NotEmpty(explanation.Touches);
        }
    }

    [Fact]
    public void VrrGuideIsReadOnlyAndLinksOfficialVendorInstructions()
    {
        var guide = Find(" DISPLAY.VRR ")!;

        Assert.Equal(ExplanationKind.Guide, guide.Kind);
        Assert.Equal("display.vrr", guide.Id);
        Assert.Contains("G-SYNC", guide.Description);
        Assert.Contains("FreeSync", guide.Description);
        Assert.Contains("Adaptive Sync", guide.Description);
        Assert.Equal("https", guide.Source!.Scheme);
        Assert.Equal(3, guide.AdditionalSources!.Count);
        Assert.All(new[] { guide.Source }.Concat(guide.AdditionalSources), source => Assert.Equal("https", source!.Scheme));
        Assert.Empty(guide.Touches);
        Assert.Equal(Strings.T("explain.reversal.guide"), guide.Reversal);
    }

    [Fact]
    public void LookupIgnoresCaseAndSpacesAndRejectsUnknownIds()
    {
        Assert.Equal("hags-on", Find("  HAGS-ON ")!.Id);
        Assert.Equal("FR-01", Find("fr-01")!.Id);
        Assert.Equal(ExplanationKind.Repair, Find("REPAIR-UAC")!.Kind);
        Assert.Null(Find("nao-existe"));
        Assert.Null(Find(""));
    }

    [Fact]
    public void TweakExplanationCarriesSourceRiskTouchesAndHowToUndo()
    {
        var uac = Find("repair-uac")!;
        Assert.StartsWith("https://learn.microsoft.com/", uac.Source!.AbsoluteUri, StringComparison.Ordinal);
        Assert.Equal("documented", uac.Evidence);
        Assert.True(uac.RequiresReboot);
        Assert.Contains("EnableLUA", Assert.Single(uac.Touches));
        Assert.Equal(Strings.T("explain.reversal.repair"), uac.Reversal);

        var hags = Find("hags-on")!;
        Assert.Contains("HwSchMode", Assert.Single(hags.Touches));
        Assert.Equal(Strings.T("explain.reversal.tweak"), hags.Reversal);
        Assert.Contains(Strings.T("explain.hw.gpu-hags"), hags.Compatibility);
        Assert.DoesNotContain("gpu-hags", hags.Compatibility);
    }

    [Fact]
    public void MetricExplanationSaysWhoMeasuresItAndNeverClaimsToChangeAnything()
    {
        var native = Find("FR-07")!;
        Assert.Equal((ExplanationKind.Metric, "native", "presentmon", "ms"), (native.Kind, native.Evidence, native.Collector, native.Unit));
        Assert.Null(native.Source);
        Assert.Equal(Strings.T("explain.reversal.metric"), native.Reversal);
        Assert.Contains("ms", native.Description);
        Assert.Equal(Strings.T("metrics.area.frames"), native.Category);

        var declared = Find("CP-19")!;
        Assert.Equal("declared", declared.Evidence);
        Assert.False(string.IsNullOrWhiteSpace(declared.Reason));
    }

    [Fact]
    public void MeasuredEvidenceOnThisPcIsShownNextToTheCatalogEvidence()
    {
        var entry = new LocalEvidenceEntry("hags-on", "GPU", "cs2", Verdict.RealGain, 4.5, 6.25, 1.2, 8.1, new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero));
        var explanation = Find("hags-on", new LocalEvidence([entry]))!;
        Assert.Equal("measured", explanation.Evidence);
        Assert.Contains("cs2", explanation.LocalResult);
        Assert.Contains("RealGain", explanation.LocalResult);
        Assert.EndsWith($"({entry.MeasuredAt.ToString("d", System.Globalization.CultureInfo.GetCultureInfo(Strings.Language))})", explanation.LocalResult);
        Assert.Null(Find("hags-on", LocalEvidence.Empty)!.LocalResult);
    }

    [Theory]
    [InlineData(Strings.Portuguese, "Windows 10 / Windows 11 (build 26100 ou mais nova) · Pro, Education · só desktop, unknown-hardware-token · pode conflitar com Vanguard, EAC")]
    [InlineData(Strings.English, "Windows 10 / Windows 11 (build 26100 or newer) · Pro, Education · desktop only, unknown-hardware-token · may conflict with Vanguard, EAC")]
    public void CompatibilityExplainsOperatingSystemBuildEditionHardwareAndAntiCheat(string language, string expected)
    {
        var originalLanguage = Strings.Language;
        try
        {
            Strings.Use(language);
            var tweak = new TweakDefinition("compat-test", "test.name", "test.description", "System", TweakLevel.Safe,
                TweakEvidence.Documented, "test.risk", false,
                new TweakCompatibility(["desktop", "unknown-hardware-token"], ["Vanguard", "EAC"],
                    new OsCompatibility(["win10", "win11"], 26100, ["Pro", "Education"])), []);

            var explanation = Explainer.Find(tweak.Id, [tweak], [], Catalog)!;

            Assert.Equal(expected, explanation.Compatibility);
        }
        finally
        {
            Strings.Use(originalLanguage);
        }
    }

    [Fact]
    public void UnrestrictedCompatibilityExplainsItsSupportedScope()
    {
        var tweak = new TweakDefinition("unrestricted-test", "test.name", "test.description", "System", TweakLevel.Safe,
            TweakEvidence.Documented, "test.risk", false, new TweakCompatibility([], []), []);

        var explanation = Explainer.Find(tweak.Id, [tweak], [], Catalog)!;

        Assert.Equal(Strings.T("explain.anyPc"), explanation.Compatibility);
    }

    [Fact]
    public void SuggestionsPutPrefixMatchesFirstAndStopAtFive()
    {
        string[] ids = ["game-mode", "game-dvr-capture", "game-dvr-background", "no-game-bar", "gamer-a", "gamer-b", "hags-on"];
        Assert.Equal(["game-mode", "game-dvr-capture", "game-dvr-background", "gamer-a", "gamer-b"], Explainer.Suggest("game", ids));
        Assert.Equal(["no-game-bar"], Explainer.Suggest("bar", ids));
        Assert.Empty(Explainer.Suggest("zzz", ids));
        Assert.Empty(Explainer.Suggest("  ", ids));
    }

    [Fact]
    public void EverySelectableTweakHasAnOfficialSourceAndUnverifiedTweaksStayIndividual()
    {
        Assert.All(Tweaks.Where(tweak => tweak.Source is not null), tweak => Assert.Equal("https", tweak.Source!.Scheme));
        var selectable = TweakLevels.Select(Tweaks, TweakLevel.Extreme);
        Assert.All(selectable, tweak => Assert.NotNull(tweak.Source));

        var withoutOfficialSource = Tweaks.Where(tweak => tweak.Source is null).ToArray();
        Assert.Equal(["mpo-off", "nvidia-power-max", "nvidia-texture-performance", "priority-separation", "telemetry-tasks"],
            withoutOfficialSource.Select(tweak => tweak.Id));
        Assert.All(withoutOfficialSource, tweak =>
        {
            Assert.Equal(TweakEvidence.Experimental, tweak.Evidence);
            Assert.True(tweak.IndividualOnly, tweak.Id);
            Assert.DoesNotContain(selectable, selected => selected.Id == tweak.Id);
        });
    }
}
