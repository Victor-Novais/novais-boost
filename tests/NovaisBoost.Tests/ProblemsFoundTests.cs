using NovaisBoost.Core;

namespace NovaisBoost.Tests;

[Collection(LanguageSensitiveTests.Name)]
public sealed class ProblemsFoundTests
{
    private static GainIndexResult Measurement(double change, double low, double high, double cv, bool unstable = false) =>
        new(1 + change / 100, change, low, high,
            low > 0 ? Verdict.RealGain : high < 0 ? Verdict.Worse : Verdict.WithinNoise,
            [1 + change / 100], cv, unstable);

    [Fact]
    public void SortsByEstimatedDiagnosticImpactAndKeepsActionAndNoMeasurementExplicit()
    {
        var report = new DiagnosticReport(70,
        [
            new("warning-b", Severity.Warning, "B", "detail B", "action B"),
            new("info", Severity.Info, "I", "detail I", "action I"),
            new("critical", Severity.Critical, "C", "detail C", "action C"),
            new("warning-a", Severity.Warning, "A", "detail A", "action A")
        ]);

        var problems = ProblemsFound.Build(report);

        Assert.Equal(["critical", "warning-a", "warning-b", "info"], problems.Items.Select(item => item.Id));
        Assert.Equal([15, 7, 7, 2], problems.Items.Select(item => item.EstimatedImpactPoints));
        Assert.All(problems.Items, item =>
        {
            Assert.Equal(ProblemGainStatus.NotMeasured, item.GainStatus);
            Assert.Null(item.MeasuredChangePercent);
            LocalizedAssert.Contains("não medido neste PC", "not measured on this PC", item.GainText);
            Assert.False(string.IsNullOrWhiteSpace(item.Action));
        });
        LocalizedAssert.Equal("Problemas encontrados", "Problems found", problems.Title);
    }

    [Fact]
    public void GainPercentIsShownOnlyWhenStableConfidenceIntervalProvesGainOrLoss()
    {
        var findings = new DiagnosticReport(80,
        [
            new("gain", Severity.Warning, "Gain", "d", "a"),
            new("noise", Severity.Warning, "Noise", "d", "a"),
            new("loss", Severity.Warning, "Loss", "d", "a"),
            new("unstable", Severity.Warning, "Unstable", "d", "a")
        ]);
        var measured = new Dictionary<string, GainIndexResult>
        {
            ["gain"] = Measurement(5, 1, 9, 2),
            ["noise"] = Measurement(5, -2, 12, 2),
            ["loss"] = Measurement(-4, -8, -1, 2),
            ["unstable"] = Measurement(10, 2, 18, 3.1)
        };

        var items = ProblemsFound.Build(findings, measured).Items.ToDictionary(item => item.Id);

        Assert.Equal(ProblemGainStatus.MeasuredGain, items["gain"].GainStatus);
        Assert.Equal(5, items["gain"].MeasuredChangePercent);
        Assert.Contains("5", items["gain"].GainText);
        Assert.Contains('%', items["gain"].GainText);
        Assert.Equal(ProblemGainStatus.NoProvenGain, items["noise"].GainStatus);
        Assert.Null(items["noise"].MeasuredChangePercent);
        Assert.Null(items["noise"].CiLowPercent);
        Assert.Null(items["noise"].CiHighPercent);
        LocalizedAssert.Contains("Sem ganho comprovado", "No proven gain", items["noise"].GainText);
        Assert.DoesNotContain("5,00%", items["noise"].GainText);
        Assert.DoesNotContain("5.00%", items["noise"].GainText);
        Assert.Equal(ProblemGainStatus.MeasuredLoss, items["loss"].GainStatus);
        Assert.Equal(-4, items["loss"].MeasuredChangePercent);
        Assert.Equal(ProblemGainStatus.Unstable, items["unstable"].GainStatus);
        Assert.Null(items["unstable"].MeasuredChangePercent);
        LocalizedAssert.Contains("Repita a medição", "Repeat the measurement", items["unstable"].GainText);
    }

    [Fact]
    public void LocalEvidenceConnectsOnlyTheLatestPairedGainIndexToMatchingFindings()
    {
        var timestamp = DateTimeOffset.UnixEpoch;
        var evidence = new LocalEvidence(
        [
            new("gain", "CPU", "fixture", Verdict.RealGain, 6, 8, 2, 12, timestamp, 8, 1, 15, 2),
            new("proven", "CPU", "fixture", Verdict.RealGain, 4, 6, 2, 9, timestamp, 6, 1, 11, 2),
            new("proven", "CPU", "fixture", Verdict.WithinNoise, 1, 1, -2, 4, timestamp.AddDays(1), 1, -2, 4, 2),
            new("unstable", "CPU", "fixture", Verdict.WithinNoise, 10, 12, 2, 22, timestamp, 10, 2, 22, 4)
        ]);
        var report = new DiagnosticReport(80,
        [
            new("gain", Severity.Warning, "Measured result", "detail", "action"),
            new("proven", Severity.Warning, "Latest result", "detail", "action"),
            new("unstable", Severity.Warning, "Unstable result", "detail", "action"),
            new("missing", Severity.Info, "No result", "detail", "action")
        ]);

        var problems = ProblemsFound.Build(report, ProblemsFound.LocalMeasurements(evidence)).Items.ToDictionary(item => item.Id);

        Assert.Equal(ProblemGainStatus.MeasuredGain, problems["gain"].GainStatus);
        Assert.Equal(8, problems["gain"].MeasuredChangePercent);
        Assert.Equal(ProblemGainStatus.NoProvenGain, problems["proven"].GainStatus);
        Assert.Null(problems["proven"].MeasuredChangePercent);
        Assert.Equal(ProblemGainStatus.Unstable, problems["unstable"].GainStatus);
        Assert.Null(problems["unstable"].MeasuredChangePercent);
        Assert.Equal(ProblemGainStatus.NotMeasured, problems["missing"].GainStatus);
    }

    [Fact]
    public void CollectiveEstimatesKeepOnlyThirtyPlusSamplesAndPositiveValidConfidenceIntervals()
    {
        var estimates = new[]
        {
            new CommunityGainEstimate("AMD CPU + NVIDIA GPU", "good", 30, 4, 1, 7),
            new CommunityGainEstimate("AMD CPU + NVIDIA GPU", "few", 29, 4, 1, 7),
            new CommunityGainEstimate("AMD CPU + NVIDIA GPU", "crosses-zero", 30, 4, 0, 7),
            new CommunityGainEstimate("AMD CPU + NVIDIA GPU", "bad-interval", 30, 4, 2, 1)
        };

        var report = ProblemsFound.Build(new DiagnosticReport(100, []), communityEstimates: estimates);

        LocalizedAssert.Equal("Evidência coletiva por classe (não medida neste PC)",
            "Community evidence by class (not measured on this PC)", report.CommunityTitle);
        Assert.Equal("good", Assert.Single(report.CommunityEstimates).Tweak);
    }
}
