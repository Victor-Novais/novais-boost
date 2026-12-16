using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>20.9 terms of use and 20.3 update offer, shown before the menu.</summary>
internal static class FirstRun
{
    public static bool EnsureTermsAccepted(AppServices app) => EnsureTermsAccepted(app, Console.IsInputRedirected);

    internal static bool EnsureTermsAccepted(AppServices app, bool redirected)
    {
        var settings = app.Settings;
        if (Terms.Accepted(settings))
            return true;
        if (redirected)
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("terms.interactive"))}[/]");
            return false;
        }
        var grid = new Grid().AddColumn();
        foreach (var line in Terms.Text)
            grid.AddRow($"• {Markup.Escape(line)}");
        AnsiConsole.Write(new Panel(grid).Header($"[bold] {Markup.Escape(Strings.T("terms.title"))} [/]").Border(BoxBorder.Rounded).BorderColor(new Color(168, 85, 247)));
        if (!ConsoleUi.Confirm(Strings.T("terms.ask")))
        {
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("terms.declined"))}[/]");
            return false;
        }
        (settings with { TermsAccepted = Terms.Version }).Save(app.DataDirectory);
        app.Log.Info($"Termo de uso {Terms.Version} aceito.");
        return true;
    }

    /// <summary>F53.1: asks for a tester-chosen PC label once; it never reads the Windows machine name.</summary>
    public static bool EnsurePcName(AppServices app) => EnsurePcName(app, Console.IsInputRedirected, AskPcName);

    internal static bool EnsurePcName(AppServices app, bool redirected, Func<string> askPcName)
    {
        if (redirected || !string.IsNullOrWhiteSpace(app.Settings.BetaOrDefault.PcName))
            return false;

        var pcName = PcNamePolicy.Normalize(askPcName());
        if (!PcNamePolicy.IsValid(pcName))
            throw new InvalidOperationException(Strings.T("beta.pcNameInvalid"));
        var settings = app.Settings;
        (settings with { Beta = settings.BetaOrDefault with { PcName = pcName } }).Save(app.DataDirectory);
        app.Log.Info(Strings.T("beta.pcNameSaved"));
        return true;
    }

    private static string AskPcName() => AnsiConsole.Prompt(new TextPrompt<string>(Markup.Escape(Strings.T("beta.pcNamePrompt")))
        .DefaultValue(Strings.T("beta.pcNameSuggested"))
        .Validate(name => PcNamePolicy.IsValid(PcNamePolicy.Normalize(name))
            ? ValidationResult.Success()
            : ValidationResult.Error(Strings.T("beta.pcNameInvalid"))));

    /// <summary>F53.2: creates a local random identifier after the interactive app startup; no network request is made.</summary>
    public static void EnsureInstallationId(AppServices app)
    {
        var result = BetaInstallationIdentity.Ensure(app.Settings, app.DataDirectory);
        if (result.Created)
            app.Log.Info(Strings.T("beta.installationIdCreated"));
    }

    /// <summary>F53.3: asks for consent only after an invitation has supplied the exact receiver.</summary>
    public static bool OfferBeta(AppServices app) => OfferBeta(app, Console.IsInputRedirected, AskBetaConsent);

    /// <summary>True when a receiver is configured (built in or imported) and the one-time consent was never asked.</summary>
    internal static bool NeedsBetaConsent(AppSettings settings)
    {
        var beta = settings.BetaOrDefault;
        return !beta.Prompted && BetaInvitation.IsValidEndpoint(beta.Endpoint) && BetaInvitation.IsValidCode(beta.Code);
    }

    /// <summary>Records the tester's single answer; after a yes, every report is sent automatically.</summary>
    internal static void SaveBetaConsent(AppServices app, bool enabled)
    {
        var settings = app.Settings;
        var beta = settings.BetaOrDefault;
        (settings with { Beta = beta with { Enabled = enabled, Prompted = true, ConsentEndpoint = enabled ? beta.Endpoint : null } })
            .Save(app.DataDirectory);
        app.Log.Info(Strings.T(enabled ? "beta.consentEnabled" : "beta.consentDeclined"));
    }

    internal static bool OfferBeta(AppServices app, bool redirected, Func<bool> askConsent)
    {
        var settings = app.Settings;
        var beta = settings.BetaOrDefault;
        if (redirected || !NeedsBetaConsent(settings))
            return false;

        var grid = new Grid().AddColumn();
        grid.AddRow(Markup.Escape(Strings.T("beta.consent.data")));
        grid.AddRow(Markup.Escape(Strings.T("beta.consent.receiver", beta.Endpoint)));
        AnsiConsole.Write(new Panel(grid).Header($"[bold]{Markup.Escape(Strings.T("beta.consent.title"))}[/]")
            .Border(BoxBorder.Rounded).BorderColor(new Color(168, 85, 247)));
        var enabled = askConsent();
        SaveBetaConsent(app, enabled);
        return enabled;
    }

    private static bool AskBetaConsent() => AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title(Markup.Escape(Strings.T("beta.consent.ask")))
        .AddChoices(Strings.T("beta.consent.send"), Strings.T("beta.consent.decline"))) == Strings.T("beta.consent.send");

    /// <summary>F21: asked once, off by default, with the exact payload shown before any decision.</summary>
    public static void OfferCommunity(AppServices app) => OfferCommunity(app, Console.IsInputRedirected);

    internal static void OfferCommunity(AppServices app, bool redirected)
    {
        var settings = app.Settings;
        if (settings.CommunityOrDefault.Prompted || redirected || CommunityClient.Configured(settings) is null)
            return;
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.21a47dde8d3ae108"));
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.79f7220c21d0bd82") +
            global::NovaisBoost.Core.Strings.T("legacy.6bbb139982be93c9") +
            global::NovaisBoost.Core.Strings.T("legacy.05ce0bd5f4b730b3"));
        if (ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.37f95635a0d3d7b2")))
        {
            var sample = Community.Build(app.Pc, [new LocalEvidenceEntry("power-plan", "Energia", "Counter-Strike 2", Verdict.RealGain, 3.2, 4.1, 1.5, 6.8, DateTimeOffset.Now)], Program.Version);
            AnsiConsole.Write(new Panel(Markup.Escape(Community.ToJson(sample))).Header(global::NovaisBoost.Core.Strings.T("legacy.073fcfc331b6ec7f")).Border(BoxBorder.Rounded));
        }
        var enabled = ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.f5582aa9ce4331c8"));
        (settings with { Community = settings.CommunityOrDefault with
        {
            Enabled = enabled,
            Prompted = true,
            Endpoint = enabled ? CommunityClient.Configured(settings) : null
        } }).Save(app.DataDirectory);
        app.Log.Info($"Base anônima: {(enabled ? "ativada" : "recusada")} pelo usuário.");
    }

    public static void OfferUpdate(AppServices app) => OfferUpdate(app, Console.IsInputRedirected);

    internal static void OfferUpdate(AppServices app, bool redirected)
    {
        if (!app.Settings.UpdatesOrDefault.Check || redirected || app.Updater.Check(app.Log) is not { } manifest)
            return;
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.05307d9badef00bf", ((object?)(Markup.Escape(manifest.Version)) ?? string.Empty), ((object?)(Program.Version) ?? string.Empty)));
        if (manifest.Notes is { Length: > 0 } notes)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(notes)}[/]");
        if (!ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.cdc2ab4afe17e606")))
            return;
        try
        {
            app.Updater.Install(manifest, app.Log);
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.2ff5e17c272cbd5f"));
        }
        catch (Exception error) when (error is InvalidDataException or InvalidOperationException or IOException or UnauthorizedAccessException
                                          or System.Net.Http.HttpRequestException or TaskCanceledException)
        {
            app.Log.Warning($"Atualização recusada: {error.Message}");
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.c412fc0e6dc148a8", ((object?)(Markup.Escape(error.Message)) ?? string.Empty)));
        }
    }
}

/// <summary>20.6: non-interactive modes for automated VM tests. They still create the restore point and the backup.</summary>
internal static class CommandLine
{
    internal static (bool Requested, bool Confirmed, bool Revert, TweakLevel? Level) ParseChanges(string[] args)
    {
        bool Has(string flag) => args.Contains(flag, StringComparer.OrdinalIgnoreCase);
        var apply = Array.FindIndex(args, arg => string.Equals(arg, "--aplicar", StringComparison.OrdinalIgnoreCase));
        var revert = Has("--reverter-tudo");
        var level = apply >= 0 && apply + 1 < args.Length && int.TryParse(args[apply + 1], out var number) && number is >= 1 and <= 3
            ? (TweakLevel?)(number - 1) : null;
        return (apply >= 0 || revert, Has("--confirmar"), revert, level);
    }

    public static int? TryRun(string[] args, AppServices app)
    {
        var command = ParseChanges(args);
        if (!command.Requested)
            return null;
        if (!command.Confirmed)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.e51043d80d65791e"));
            return 2;
        }
        if (command.Revert)
        {
            var changes = app.Engine.RevertAll(dryRun: false);
            app.Log.Info($"--reverter-tudo: {changes.Count} valor(es) restaurado(s).");
            AnsiConsole.MarkupLine($"[green]{changes.Count} valor(es) restaurado(s).[/]");
            return 0;
        }
        if (command.Level is not { } level)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.deb2c5ad3091e666"));
            return 2;
        }
        var avoided = app.AvoidedTweaks;
        var reviewed = new Dictionary<string, IReadOnlyList<SettingChange>>(StringComparer.Ordinal);
        var batch = new List<TweakDefinition>();
        foreach (var tweak in TweakLevels.Select(app.AllTweaks, level, app.LocalEvidence)
                     .Where(tweak => !avoided.Contains(tweak.Id) && app.Engine.CheckCompatibility(tweak) is null))
        {
            var changes = app.Engine.Detect(tweak);
            if (changes.Count == 0)
                continue;
            reviewed[tweak.Id] = changes;
            batch.Add(tweak);
        }
        var results = app.Engine.ApplyBatch(batch, reviewed);
        var failed = results.Where(result => result.Error is not null).ToArray();
        foreach (var failure in failed)
            AnsiConsole.MarkupLine($"[red]✗ {Markup.Escape(failure.Tweak.Id)}: {Markup.Escape(failure.Error!)}[/]");
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.c24907ec28bcbae3", ((object?)(results.Count - failed.Length) ?? string.Empty), ((object?)(failed.Length) ?? string.Empty)));
        return failed.Length == 0 ? 0 : 3;
    }
}

/// <summary>20.10: [11] Configurações — the settings.json options, validated and saved atomically.</summary>
internal sealed class SettingsView(AppServices app)
{
    public void Run()
    {
        while (true)
        {
            var settings = app.Settings;
            var options = Options(settings, AskPsu, AskPcName);

            var table = new Table().Border(TableBorder.Rounded).BorderColor(new Color(168, 85, 247)).AddColumn("#").AddColumn(Strings.T("settings.option")).AddColumn(Strings.T("settings.value"));
            for (var index = 0; index < options.Length; index++)
                table.AddRow((index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), Markup.Escape(options[index].Label), Markup.Escape(options[index].Value));
            AnsiConsole.Write(table);
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("settings.hint", Path.Combine(app.DataDirectory, AppSettings.FileName)))}[/]");
            var choice = ConsoleUi.ReadChoice();
            if (!int.TryParse(choice, out var number) || number < 1 || number > options.Length)
                return;
            if (options[number - 1].Label == Strings.T("settings.betaDelete"))
            {
                BetaDeletionClient.RequestDeletion(app);
                continue;
            }
            try
            {
                var updated = options[number - 1].Toggle(settings);
                updated.Save(app.DataDirectory);
                Strings.Use(updated.Language);
                if (updated.PcOrDefault.FormFactor != settings.PcOrDefault.FormFactor)
                {
                    app.Refresh();
                    if (updated.PcOrDefault.FormFactor == FormFactorPreference.Desktop && FormFactorProbe.Detect(updated.PcOrDefault.FormFactor, app.Log).DesktopOverrideIgnored)
                        HardwareCard.DrawOverrideWarning();
                }
                app.Log.Info($"Configuração alterada: {options[number - 1].Label}.");
                AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("settings.saved"))}[/] [grey]{Markup.Escape(Strings.T("settings.savedHint"))}[/]");
            }
            catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException)
            {
                AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("settings.saveFailed", error.Message))}[/]");
            }
        }
    }

    internal static (string Label, string Value, Func<AppSettings, AppSettings> Toggle)[] Options(AppSettings settings, Func<PcSettings> askPsu,
        Func<string, string>? askPcName = null)
    {
        var guardian = settings.GuardianOrDefault;
        var cleanup = settings.CleanupOrDefault;
        var beta = settings.BetaOrDefault;
        var betaHasInvitation = BetaInvitation.IsValidEndpoint(beta.Endpoint) && BetaInvitation.IsValidCode(beta.Code);
        var (formLabel, nextForm) = settings.PcOrDefault.FormFactor switch
        {
            FormFactorPreference.Desktop => ("formFactor.desktop", FormFactorPreference.Laptop),
            FormFactorPreference.Laptop => ("formFactor.laptop", FormFactorPreference.Auto),
            _ => ("formFactor.auto", FormFactorPreference.Desktop)
        };
        return
        [
            (Strings.T("settings.gamePriority"), guardian.GamePriority == PriorityLevel.High ? Strings.T("settings.high") : Strings.T("settings.aboveNormal"),
                s => s with { Guardian = guardian with { GamePriority = guardian.GamePriority == PriorityLevel.High ? PriorityLevel.AboveNormal : PriorityLevel.High } }),
            (Strings.T("settings.touchProtected"), OnOff(guardian.TouchProtectedGames), s => s with { Guardian = guardian with { TouchProtectedGames = !guardian.TouchProtectedGames } }),
            (Strings.T("settings.efficiency"), OnOff(guardian.EfficiencyMode), s => s with { Guardian = guardian with { EfficiencyMode = !guardian.EfficiencyMode } }),
            (Strings.T("settings.backgroundCpuSets"), OnOff(guardian.BackgroundCpuSets), s => s with { Guardian = guardian with { BackgroundCpuSets = !guardian.BackgroundCpuSets } }),
            (Strings.T("settings.gameCpuSets"), OnOff(guardian.GameCpuSets), s => s with { Guardian = guardian with { GameCpuSets = !guardian.GameCpuSets } }),
            (Strings.T("settings.obsCpuSets"), OnOff(guardian.ObsCpuSets), s => s with { Guardian = guardian with { ObsCpuSets = !guardian.ObsCpuSets } }),
            (Strings.T("settings.powerPlan"), OnOff(guardian.PowerPlanDuringGame), s => s with { Guardian = guardian with { PowerPlanDuringGame = !guardian.PowerPlanDuringGame } }),
            (Strings.T("settings.standby"), OnOff(guardian.StandbyPurge), s => s with { Guardian = guardian with { StandbyPurge = !guardian.StandbyPurge } }),
            (Strings.T("settings.wifi"), OnOff(guardian.WifiScanOff), s => s with { Guardian = guardian with { WifiScanOff = !guardian.WifiScanOff } }),
            (Strings.T("settings.browsers"), OnOff(cleanup.Browsers), s => s with { Cleanup = cleanup with { Browsers = !cleanup.Browsers } }),
            (Strings.T("settings.launchers"), OnOff(cleanup.Launchers), s => s with { Cleanup = cleanup with { Launchers = !cleanup.Launchers } }),
            (Strings.T("settings.updates"), OnOff(settings.UpdatesOrDefault.Check), s => s with { Updates = settings.UpdatesOrDefault with { Check = !settings.UpdatesOrDefault.Check } }),
            (Strings.T("formFactor.label"), Strings.T(formLabel), s => s with { Pc = s.PcOrDefault with { FormFactor = nextForm } }),
            (Strings.T("settings.community"), OnOff(settings.CommunityOrDefault.Enabled),
                s => s with { Community = settings.CommunityOrDefault with
                {
                    Enabled = !settings.CommunityOrDefault.Enabled,
                    Prompted = true,
                    Endpoint = !settings.CommunityOrDefault.Enabled ? CommunityClient.Configured(s) : null
                } }),
            (Strings.T("settings.pcName"), beta.PcName ?? Strings.T("beta.pcNameSuggested"), s => RenamePc(s, askPcName ?? AskPcName)),
            (Strings.T("settings.beta"), betaHasInvitation ? OnOff(BetaConsentGate.IsAllowed(settings)) : Strings.T("beta.inviteMissing"), ToggleBetaConsent),
            (Strings.T("settings.betaDelete"), CanRequestDeletion(beta) ? Strings.T("beta.deletionAvailable") : Strings.T("beta.deletionUnavailable"), s => s),
            (Strings.T("settings.errors"), OnOff(settings.ErrorReportsOrDefault.Enabled),
                s => s with { ErrorReports = settings.ErrorReportsOrDefault with
                {
                    Enabled = !settings.ErrorReportsOrDefault.Enabled,
                    Endpoint = !settings.ErrorReportsOrDefault.Enabled ? s.BetaOrDefault.Endpoint : null
                } }),
            (Strings.T("settings.psu"), settings.PcOrDefault.PsuWatts is { } watts ? $"{watts} W {settings.PcOrDefault.PsuRating}" : Strings.T("settings.psuUnknown"),
                s => s with { Pc = askPsu() with { FormFactor = s.PcOrDefault.FormFactor } }),
            (Strings.T("settings.language"), settings.Language ?? "auto",
                s => s with { Language = settings.Language switch { null or "auto" => Strings.Portuguese, Strings.Portuguese => Strings.English, _ => "auto" } })
        ];
    }

    private static AppSettings RenamePc(AppSettings settings, Func<string, string> askPcName)
    {
        var beta = settings.BetaOrDefault;
        var name = PcNamePolicy.Normalize(askPcName(beta.PcName ?? Strings.T("beta.pcNameSuggested")));
        if (!PcNamePolicy.IsValid(name))
            throw new InvalidDataException(Strings.T("beta.pcNameInvalid"));
        return settings with { Beta = beta with { PcName = name } };
    }

    private static string AskPcName(string current) => AnsiConsole.Prompt(new TextPrompt<string>(Markup.Escape(Strings.T("beta.pcNamePrompt")))
        .DefaultValue(current)
        .Validate(name => PcNamePolicy.IsValid(PcNamePolicy.Normalize(name))
            ? ValidationResult.Success()
            : ValidationResult.Error(Strings.T("beta.pcNameInvalid"))));

    private static bool CanRequestDeletion(BetaSettings beta) => BetaInvitation.IsValidEndpoint(beta.Endpoint) &&
        BetaInvitation.IsValidCode(beta.Code) && Guid.TryParseExact(beta.InstallationId, "D", out var id) && id != Guid.Empty;

    private static AppSettings ToggleBetaConsent(AppSettings settings)
    {
        var beta = settings.BetaOrDefault;
        if (beta.Enabled)
            return settings with { Beta = beta with { Enabled = false, ConsentEndpoint = null } };
        if (!beta.Prompted || !BetaInvitation.IsValidEndpoint(beta.Endpoint) || !BetaInvitation.IsValidCode(beta.Code))
            throw new InvalidDataException(Strings.T("beta.inviteRequired"));
        return settings with { Beta = beta with { Enabled = true, ConsentEndpoint = beta.Endpoint } };
    }

    private static PcSettings AskPsu()
    {
        var watts = AnsiConsole.Prompt(new TextPrompt<int>(Markup.Escape(Strings.T("settings.psuWatts")))
            .Validate(value => value == 0 || value is >= 200 and <= 3000 ? ValidationResult.Success() : ValidationResult.Error(Strings.T("settings.psuRange"))));
        if (watts == 0)
            return new PcSettings();
        return new PcSettings(watts, AnsiConsole.Prompt(new SelectionPrompt<PsuRating>().Title(Markup.Escape(Strings.T("settings.psuRating"))).AddChoices(Enum.GetValues<PsuRating>())));
    }

    private static string OnOff(bool value) => value ? Strings.T("settings.on") : Strings.T("settings.off");
}
