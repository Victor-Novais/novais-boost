using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class CommandLineTests
{
    [Theory]
    [InlineData("--doctor", "Doctor")]
    [InlineData("--DIAGNOSTICO", "Diagnostic")]
    [InlineData("--simular", "Simulate")]
    [InlineData("--reparar", "Repair")]
    [InlineData("--METRICAS", "Metrics")]
    public void JsonModeAcceptsEitherArgumentOrder(string flag, string expected)
    {
        foreach (var args in new[] { new[] { flag, "--JSON" }, new[] { "--json", flag } })
        {
            var request = ReadOnlyCommand.Parse(args);
            Assert.True(request.Json);
            Assert.Equal(expected, request.Mode.ToString());
            Assert.Null(request.ErrorKey);
        }
    }

    [Fact]
    public void LaboratoryPlanParsesScenarioGroupAndRounds()
    {
        var request = ReadOnlyCommand.Parse(["--laboratorio", "cs2-demo", "--grupo", "Energia", "--rodadas", "4", "--json"]);
        var options = LaboratoryOptions.Parse(["--laboratorio", "cs2-demo", "--grupo", "Energia", "--rodadas", "4"], request.Json);

        Assert.Equal(ReadOnlyMode.Laboratory, request.Mode);
        Assert.Null(request.ErrorKey);
        Assert.Equal(("cs2-demo", "Energia", 4), (options.ScenarioId, options.Group, options.Rounds));
        Assert.Null(options.ErrorKey);
    }

    [Fact]
    public void LaboratoryPlanRejectsMissingOrInvalidArguments()
    {
        Assert.Equal("lab.missingScenario", LaboratoryOptions.Parse(["--laboratorio"], false).ErrorKey);
        Assert.Equal("lab.missingGroup", LaboratoryOptions.Parse(["--laboratorio", "cs2-demo"], false).ErrorKey);
        Assert.Equal("lab.badRounds", LaboratoryOptions.Parse(["--laboratorio", "cs2-demo", "--grupo", "x", "--rodadas", "2"], false).ErrorKey);
    }

    [Fact]
    public void ObsCostModeParsesGameAndAlternationCount()
    {
        var args = new[] { "--obs-custo", "cs2", "--rodadas", "4" };
        var request = ReadOnlyCommand.Parse(args);
        var options = ObsCaptureCostOptions.Parse(args);

        Assert.Equal(ReadOnlyMode.ObsCost, request.Mode);
        Assert.Null(request.ErrorKey);
        Assert.Equal(("cs2", 4), (options.GameId, options.Rounds));
        Assert.Null(options.ErrorKey);
        Assert.Equal("obsCost.missingGame", ObsCaptureCostOptions.Parse(["--obs-custo"]).ErrorKey);
        Assert.Equal("obsCost.badRounds", ObsCaptureCostOptions.Parse(["--obs-custo", "cs2", "--rodadas", "2"]).ErrorKey);
    }

    [Theory]
    [InlineData("--aplicar")]
    [InlineData("--reverter-tudo")]
    [InlineData("--desinstalar")]
    [InlineData("--ajuda")]
    public void JsonAloneCannotSelectAnUnsupportedCommand(string flag)
    {
        var request = ReadOnlyCommand.Parse([flag, "--json"]);
        Assert.Null(request.Mode);
        Assert.Equal("cli.jsonUsage", request.ErrorKey);
    }

    [Theory]
    [InlineData("--doctor", "--reparar")]
    [InlineData("--diagnostico", "--simular")]
    public void ReadOnlyModesCannotBeCombined(string first, string second)
    {
        Assert.Equal("cli.readOnlyConflict", ReadOnlyCommand.Parse([first, second]).ErrorKey);
        Assert.Equal("cli.jsonUsage", ReadOnlyCommand.Parse([first, second, "--json"]).ErrorKey);
    }

    [Fact]
    public void BetaInvitationImportCannotBeCombinedWithOptimization()
    {
        Assert.Equal("cli.readOnlyConflict", ReadOnlyCommand.Parse(["--otimizar", "--beta-convite", "invite.json"]).ErrorKey);
        Assert.Equal("cli.readOnlyConflict", ReadOnlyCommand.Parse(["--doctor", "--beta-convite", "invite.json"]).ErrorKey);
    }

    [Fact]
    public void SimulationLevelIsCompetitiveUnlessExplicitlyExtreme()
    {
        Assert.Equal(TweakLevel.Competitive, ReadOnlyCommand.Parse(["--simular"]).Level);
        Assert.Equal(TweakLevel.Extreme, ReadOnlyCommand.Parse(["--simular", "--extremo", "--json"]).Level);
    }

    [Fact]
    public void ApplicationTestModeParsesConfirmationAndRejectsCombinedWriteCommands()
    {
        var request = ReadOnlyCommand.Parse(["--teste-aplicacao", "--confirmar"]);
        Assert.Equal(ReadOnlyMode.ApplicationTest, request.Mode);
        Assert.Null(request.ErrorKey);
        Assert.Equal("cli.readOnlyConflict", ReadOnlyCommand.Parse(["--teste-aplicacao", "--aplicar", "1"]).ErrorKey);
        Assert.Equal("cli.readOnlyConflict", ReadOnlyCommand.Parse(["--teste-aplicacao", "--doctor"]).ErrorKey);
    }

    [Theory]
    [InlineData("1", TweakLevel.Safe)]
    [InlineData("2", TweakLevel.Competitive)]
    [InlineData("3", TweakLevel.Extreme)]
    [InlineData("0", null)]
    [InlineData("4", null)]
    [InlineData("--confirmar", null)]
    public void ApplyParsesOnlySupportedLevels(string argument, TweakLevel? expected)
    {
        var command = CommandLine.ParseChanges(["--APLICAR", argument, "--CONFIRMAR"]);
        Assert.True(command.Requested);
        Assert.True(command.Confirmed);
        Assert.Equal(expected, command.Level);
    }

    [Fact]
    public void RevertRequiresExplicitConfirmation()
    {
        var command = CommandLine.ParseChanges(["--reverter-tudo"]);
        Assert.True(command.Requested);
        Assert.True(command.Revert);
        Assert.False(command.Confirmed);
    }

    [Fact]
    public void ReadOnlyFlagsDoNotRequestChanges()
    {
        Assert.False(CommandLine.ParseChanges(["--simular", "--json"]).Requested);
    }

    [Fact]
    public void RepairJsonIncludesChangesAndUnreadableReasons()
    {
        var tweak = Sample("repair-id");
        var scan = new RepairScan([(tweak, [new SettingChange("valor", "0", "1")])], [(Sample("other-id"), "acesso negado")]);
        using var json = Serialize(ReadOnlyCommand.RepairReport(scan));
        var root = json.RootElement;
        Assert.Equal("repair-id", root.GetProperty("found")[0].GetProperty("id").GetString());
        Assert.Equal("1", root.GetProperty("found")[0].GetProperty("changes")[0].GetProperty("expected").GetString());
        Assert.Equal("acesso negado", root.GetProperty("unreadable")[0].GetProperty("reason").GetString());
    }

    [Fact]
    public void RepairJsonIncludesAHistoryBasedRevertSuggestionWithoutClaimingCause()
    {
        var at = DateTimeOffset.UnixEpoch.AddHours(3);
        var suggestion = new CrashAfterAdjustmentSuggestion("GPU", ["gpu-profile"], ["GPU profile"], at, at.AddMinutes(2));
        using var json = Serialize(ReadOnlyCommand.RepairReport(new RepairScan([], []), suggestion));
        var proposed = json.RootElement.GetProperty("suggestedRevert");

        Assert.Equal("GPU", proposed.GetProperty("category").GetString());
        Assert.Equal("gpu-profile", proposed.GetProperty("tweakIds")[0].GetString());
        Assert.True(proposed.GetProperty("correlationOnly").GetBoolean());
    }

    [Fact]
    public void SimulationJsonIncludesLevelSkippedChangesAndAntiCheatWarnings()
    {
        var tweak = Sample("pending-id");
        var excluded = Sample("excluded-id");
        var scan = new SimulationScan([(tweak, [new SettingChange("valor", "0", "1")])],
            [(Sample("skipped-id"), "incompatível")], 2,
            [new TweakPlanExclusion(excluded, new TweakOutcome(excluded.Id, TweakOutcomeStatus.Skipped, TweakOutcomeReason.Hardware))],
            [new TweakOutcome("already-set-id", TweakOutcomeStatus.AlreadySet)]);
        using var json = Serialize(ReadOnlyCommand.SimulationReport(TweakLevel.Extreme, scan, new Dictionary<string, string> { [tweak.Id] = "Vanguard" }));
        var root = json.RootElement;
        Assert.Equal("extreme", root.GetProperty("level").GetString());
        Assert.Equal(2, root.GetProperty("alreadyApplied").GetInt32());
        Assert.Equal("documented", root.GetProperty("pending")[0].GetProperty("evidence").GetString());
        Assert.Equal("Vanguard", root.GetProperty("pending")[0].GetProperty("warning").GetString());
        Assert.Equal("incompatível", root.GetProperty("skipped")[0].GetProperty("reason").GetString());
        Assert.Equal("excluded-id", root.GetProperty("excluded")[0].GetProperty("id").GetString());
        Assert.Equal("skipped", root.GetProperty("excluded")[0].GetProperty("status").GetString());
        Assert.Equal("hardware", root.GetProperty("excluded")[0].GetProperty("reason").GetString());
        Assert.Equal("already-set-id", root.GetProperty("alreadySet")[0].GetProperty("tweakId").GetString());
        Assert.Equal("alreadySet", root.GetProperty("alreadySet")[0].GetProperty("status").GetString());
    }

    internal static JsonDocument Serialize(object payload)
    {
        using var output = new StringWriter();
        ReadOnlyCommand.WriteJson(output, payload);
        return JsonDocument.Parse(output.ToString());
    }

    private static TweakDefinition Sample(string id) => new(id, "Nome", "Descrição", "Sistema", TweakLevel.Safe,
        TweakEvidence.Documented, "Baixo", false, new([], []), []);
}
