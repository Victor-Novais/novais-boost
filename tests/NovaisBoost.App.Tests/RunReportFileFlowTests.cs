using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class RunReportFileFlowTests
{
    [Fact]
    public void CancelledMenuReviewSavesRedactedJsonMarkdownAndHtml()
    {
        using var fixture = new MenuFixture();
        var privateName = Environment.UserName;
        var app = fixture.Create([MenuFixture.Tweak("report-fixture", $"CPU {privateName} tuning")]);

        ConsoleReviewTests.Draw(ui => ui.ReviewAndApply(app.StaticTweaks), app, "0\n");

        var files = Directory.GetFiles(Path.Combine(fixture.Directory, "relatorios"));
        Assert.Equal(3, files.Length);
        var json = File.ReadAllText(Assert.Single(files, file => file.EndsWith(".json", StringComparison.Ordinal)));
        var markdown = File.ReadAllText(Assert.Single(files, file => file.EndsWith(".md", StringComparison.Ordinal)));
        var html = File.ReadAllText(Assert.Single(files, file => file.EndsWith(".html", StringComparison.Ordinal)));
        var redacted = Strings.T("runReport.value.redacted");
        Assert.Contains(redacted, json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(redacted, markdown, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(redacted, html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(privateName, json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(privateName, markdown, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(privateName, html, StringComparison.OrdinalIgnoreCase);
        using var document = JsonDocument.Parse(json);
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(12, document.RootElement.EnumerateObject().Count() - 1);
        var outcome = document.RootElement.GetProperty("tweakResults")[0].GetProperty("outcome");
        Assert.Equal("skipped", outcome.GetProperty("status").GetString());
        Assert.Equal(Strings.T("runReport.value.simulationSkipped"), outcome.GetProperty("error").GetString());
        Assert.Equal(Strings.T("runReport.protection.simulation"),
            document.RootElement.GetProperty("protection").GetProperty("restorePointSkipReason").GetString());
    }

    [Fact]
    public void OptimizePreviewReturnsTheSavedReportFileSetWithoutApplyingTweaks()
    {
        using var fixture = new MenuFixture();
        var tweak = MenuFixture.Tweak("preview-fixture", "Prévia sintética");
        var app = fixture.Create([tweak]);
        var reports = Path.Combine(fixture.Directory, "shared-reports");
        var fallback = Path.Combine(fixture.Directory, "private-reports");
        using var output = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(output);
        try
        {
            var exitCode = OptimizationView.Run(app, null, vrr: false, confirm: false, json: true, reports, fallback);
            Assert.Equal(0, exitCode);
        }
        finally
        {
            Console.SetOut(previous);
        }

        using var json = JsonDocument.Parse(output.ToString());
        var files = json.RootElement.GetProperty("runReportFiles");
        Assert.Equal(Path.GetFullPath(reports), Path.GetFullPath(files.GetProperty("directory").GetString()!));
        Assert.Equal(3, Directory.GetFiles(reports).Length);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void RepairScanSavesTheDetectedRepairsAsAReport()
    {
        using var fixture = new MenuFixture();
        var repair = MenuFixture.Tweak("repair-fixture", "Reparo sintético");
        var app = fixture.Create([repair]);
        var scan = new RepairScan([(repair, [new SettingChange("fixture", "0", "1")])], []);
        var directory = Path.Combine(fixture.Directory, "repair-reports");

        var files = RepairView.SaveRunReport(app, scan, DateTimeOffset.UnixEpoch, TimeSpan.FromSeconds(1), null, null,
            directory, Path.Combine(fixture.Directory, "fallback"));

        Assert.Equal(3, Directory.GetFiles(directory).Length);
        using var json = JsonDocument.Parse(File.ReadAllText(files.Json));
        Assert.Equal("repair-fixture", json.RootElement.GetProperty("repairs").GetProperty("results")[0].GetProperty("id").GetString());
        Assert.Equal(Strings.T("runReport.value.detected"), json.RootElement.GetProperty("repairs").GetProperty("results")[0].GetProperty("status").GetString());
    }

    [Fact]
    public void AlreadySetAdjustmentIsOutsideThePlanAndHasAKnownResult()
    {
        using var fixture = new MenuFixture();
        var tweak = MenuFixture.Tweak("already-set-report", "Ajuste já aplicado");
        fixture.Values[tweak.Id] = RegistryValue.From(RegistryValueType.Dword, 1);
        var app = fixture.Create([tweak]);

        ConsoleReviewTests.Draw(ui => ui.ReviewAndApply([tweak]), app, "");

        var path = Assert.Single(Directory.GetFiles(Path.Combine(fixture.Directory, "relatorios"), "*.json"));
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        Assert.Empty(json.RootElement.GetProperty("plan").GetProperty("included").EnumerateArray());
        var excluded = Assert.Single(json.RootElement.GetProperty("plan").GetProperty("excluded").EnumerateArray());
        Assert.Equal(Strings.T("tweakOutcome.status.alreadySet"), excluded.GetProperty("reasonDetail").GetString());
        Assert.Equal("alreadySet", json.RootElement.GetProperty("tweakResults")[0].GetProperty("outcome").GetProperty("status").GetString());
    }
}
