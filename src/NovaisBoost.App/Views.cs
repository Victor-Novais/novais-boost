using System.Diagnostics;
using System.Globalization;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>Menu screens 3 to 9. Changes always go through ConsoleUi.ReviewAndApply (preview, confirmation, backup).</summary>
internal sealed class Views(AppServices app, ConsoleUi ui)
{
    private static readonly Color Purple = new(168, 85, 247);

    // ------------------------------------------------------------------ [3] Perfil do meu Hardware
    public void HardwareProfile()
    {
        var profiles = Spin("Identificando o hardware...", () => app.Profiles);
        AskPowerSupply();
        DrawBiosGuide(app.Pc.Board);
        DrawDriverGuide(app.Pc);
        if (profiles.Count == 0)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.b2c021cd08e08593"));
            return;
        }

        foreach (var group in profiles.GroupBy(profile => profile.Component))
        {
            var grid = new Grid().AddColumn();
            foreach (var profile in group)
            {
                grid.AddRow($"[bold #C084FC]{Markup.Escape(Strings.T(profile.Name))}[/]");
                foreach (var advice in profile.Recommendations)
                    grid.AddRow($"  • [bold]{Markup.Escape(Strings.T(advice.Title))}[/] [grey]— {Markup.Escape(Strings.T(advice.Detail))}[/]");
            }
            AnsiConsole.Write(new Panel(grid).Header($"[bold] {Markup.Escape(group.Key)} [/]").Border(BoxBorder.Rounded).BorderColor(Purple));
        }

        var bios = profiles.SelectMany(profile => profile.Bios)
            .Concat(app.Pc.Cpu?.Classification is { } cpu ? [cpu.BiosNote] : [])
            .Select(Strings.T).Distinct().ToArray();
        if (bios.Length > 0)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.e2fe5924632b5a28"));
            foreach (var item in bios)
                AnsiConsole.MarkupLine($"  [#C084FC]☐[/] {Markup.Escape(item)}");
        }
        foreach (var avoid in app.AvoidedTweaks)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.9adf9b9a51476ac6", ((object?)(Markup.Escape(avoid)) ?? string.Empty)));

        var recommended = profiles.SelectMany(profile => profile.Tweaks).Distinct().Except(app.AvoidedTweaks).ToHashSet();
        var tweaks = app.AllTweaks.Where(tweak => recommended.Contains(tweak.Id)).ToArray();
        if (tweaks.Length > 0 && ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.b7287cdeb0917889")))
            ui.ReviewAndApply(tweaks);
    }

    internal static void DrawBiosGuide(BoardInfo? board)
    {
        if (DataCatalog.Bios().For(board) is not { } menu)
            return;

        AnsiConsole.WriteLine(Strings.T("bios.guide.title", board!.Product, menu.Socket));
        foreach (var (setting, path) in menu.Paths)
            AnsiConsole.WriteLine(Strings.T("bios.guide.setting", Strings.T("bios.guide." + setting), path));
        AnsiConsole.WriteLine(Strings.T("bios.guide.example"));
        AnsiConsole.WriteLine(Strings.T("guides.source", menu.Source.AbsoluteUri));
    }

    internal static void DrawDriverGuide(HardwareSnapshot pc)
    {
        var releases = DataCatalog.DriverReleases();
        foreach (var gpu in pc.Gpus)
        {
            if (DriverGuides.For(gpu, pc.Os, releases) is not { } advice)
                continue;

            AnsiConsole.WriteLine(Strings.T("drivers.guide.installed", gpu.Name, gpu.DriverVersion ?? Strings.T("drivers.guide.unknown")));
            AnsiConsole.WriteLine(Strings.T(advice.Comparison switch
            {
                < 0 => "drivers.guide.older",
                0 => "drivers.guide.same",
                > 0 => "drivers.guide.newer",
                _ => "drivers.guide.checkModel"
            }, advice.Reference.Version, advice.Reference.CheckedOn));
            if (advice.Comparable)
                AnsiConsole.WriteLine(Strings.T("guides.source", advice.Reference.Source.AbsoluteUri));
            AnsiConsole.WriteLine(Strings.T("drivers.guide.download", advice.Reference.Downloads.AbsoluteUri));
            AnsiConsole.WriteLine(Strings.T("drivers.guide.cleanInstall", advice.Reference.Install.AbsoluteUri));
        }
    }

    /// <summary>23.5: the PSU cannot be detected; an optional answer improves the stability and overclock advice.</summary>
    private void AskPowerSupply()
    {
        var settings = app.Settings;
        if (settings.PcOrDefault.PsuWatts is { } known)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.cf949faf91e85552", ((object?)(known) ?? string.Empty), ((object?)(settings.PcOrDefault.PsuRating) ?? string.Empty)));
        }
        else if (!Console.IsInputRedirected && ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.937b954c7308a82b")))
        {
            var watts = AnsiConsole.Prompt(new TextPrompt<int>(global::NovaisBoost.Core.Strings.T("legacy.98e0633d65e14586"))
                .Validate(value => value is >= 200 and <= 3000 ? ValidationResult.Success() : ValidationResult.Error("Entre 200 e 3000 W.")));
            var rating = AnsiConsole.Prompt(new SelectionPrompt<PsuRating>().Title(global::NovaisBoost.Core.Strings.T("legacy.d0d898acbe0b9594"))
                .AddChoices(Enum.GetValues<PsuRating>()));
            settings = settings with { Pc = new PcSettings(watts, rating) };
            settings.Save(app.DataDirectory);
            app.Log.Info($"Fonte informada pelo usuário: {watts} W, {rating}.");
        }
        if (PowerSupply.Evaluate(app.Pc, settings.PcOrDefault) is { } finding)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    // ------------------------------------------------------------------ [4] Jogos & Streaming
    public void Games()
    {
        var games = Spin(global::NovaisBoost.Core.Strings.T("legacy.b729c0ec44e496e0"), () => app.Games);
        if (games.Count == 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.fafde6b88473100b"));
        else
        {
            var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple)
                .AddColumn("Jogo").AddColumn("Anti-cheat").AddColumn("Executável");
            foreach (var game in games)
                table.AddRow(Markup.Escape(game.Game.Name), Markup.Escape(game.Game.AntiCheat), $"[grey]{Markup.Escape(game.ExecutablePath)}[/]");
            AnsiConsole.Write(table);
        }

        foreach (var game in games.Select(item => item.Game).DistinctBy(game => game.Id))
        {
            AnsiConsole.MarkupLine($"[bold #C084FC]{Markup.Escape(game.Name)}[/]");
            if (game.LaunchOptions is { } launch)
                AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.f995d00fa01ddd3b", ((object?)(Markup.Escape(launch)) ?? string.Empty)));
            foreach (var tip in game.Tips)
                AnsiConsole.MarkupLine($"  • {Markup.Escape(tip)}");
            if (game.Guide is { } guide)
                DrawGameGuide(guide);
        }

        DrawAntiCheat(games, DateOnly.FromDateTime(DateTime.Now));
        GamePresetsOffer(games);
        GpuProfilesOffer(games);

        var gpu = app.Pc.Gpus.FirstOrDefault(item => item.IsDiscrete) ?? (app.Pc.Gpus.Count > 0 ? app.Pc.Gpus[0] : null);
        if (gpu is not null)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.e1641e0242cb78f1", ((object?)(Markup.Escape(gpu.Name)) ?? string.Empty), ((object?)(Markup.Escape(EncoderAdvice(gpu))) ?? string.Empty)));
        if (games.Any(game => game.Game.Id == "obs"))
            StreamingAdvice();

        var tweaks = app.DynamicTweaks.Where(tweak => tweak.Id is "games-gpu-preference" or "games-qos").ToArray();
        if (tweaks.Length > 0 && ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.fccf7d2819dcc192")))
            ui.ReviewAndApply(tweaks);
    }

    internal static void DrawGameGuide(GameGuide guide)
    {
        AnsiConsole.WriteLine(Strings.T(guide.Text));
        AnsiConsole.WriteLine(Strings.T("guides.source", guide.Source));
    }

    internal static void DrawAntiCheat(IEnumerable<InstalledGame> games, DateOnly today)
    {
        var rules = games.SelectMany(game => AntiCheatCatalog.Embedded.ForGame(game.Game.Id, game.Release)).Distinct().ToArray();
        if (rules.Length == 0)
            return;
        AnsiConsole.MarkupLine($"[bold]{Markup.Escape(Strings.T("anticheat.requirements"))}[/]");
        foreach (var rule in rules)
        {
            var requirements = rule.Requirements.Count == 0 ? Strings.T("anticheat.unknown")
                : string.Join(", ", rule.Requirements.OrderBy(pair => pair.Key).Select(pair =>
                    Strings.T("anticheat." + pair.Value, Strings.T("anticheat." + pair.Key))));
            var entry = Strings.T("anticheat.rule", rule.Title, rule.Product, rule.Release, requirements, rule.CheckedOn);
            AnsiConsole.MarkupLine(Markup.Escape(entry));
            if (rule.NeedsReview(today))
                AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("anticheat.review", rule.Sources[0]))}[/]");
        }
    }

    /// <summary>15.1–15.3: competitive presets written into the game's own configuration file (game closed, full-file backup).</summary>
    private void GamePresetsOffer(IReadOnlyList<InstalledGame> games)
    {
        var found = app.ViewTools.GamePresets(games);
        if (found.Count == 0)
        {
            if (games.Any(item => item.Game.Guide is not null))
                AnsiConsole.WriteLine(Strings.T("guides.presetUnavailable"));
            return;
        }
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.725275ca028eed05", ((object?)(Markup.Escape(string.Join(", ", found.Select(item => item.Preset.Name)))) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.09273a861536eab2"));
        if (!ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.88e667b53766a8f0")))
            return;

        int? hz = app.Pc.Displays.Count > 0 ? app.Pc.Displays.Max(display => display.MaxHz) : null;
        bool? vrr = null;
        var tweaks = new List<TweakDefinition>();
        foreach (var (preset, files) in found)
        {
            int? cap = null;
            if (hz is > 0 && preset.Files.Any(file => file.Settings.Any(setting => setting.Value == GamePresets.FrameCapToken)))
            {
                vrr ??= ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.8021c623ef3ec6c4", ((object?)(hz) ?? string.Empty)));
                cap = FrameCap.For(hz.GetValueOrDefault(), vrr.Value, preset.Reflex);
                AnsiConsole.MarkupLine(cap is { } value
                    ? global::NovaisBoost.Core.Strings.T("legacy.e43ae9f808fbd2c2", ((object?)(Markup.Escape(preset.Name)) ?? string.Empty), ((object?)(value) ?? string.Empty), ((object?)((preset.Reflex ? " + Reflex" : "")) ?? string.Empty), ((object?)(hz) ?? string.Empty))
                    : global::NovaisBoost.Core.Strings.T("legacy.940513b4d4bab828", ((object?)(Markup.Escape(preset.Name)) ?? string.Empty)));
            }
            tweaks.AddRange(GamePresets.Build(preset, files, cap));
            if (preset.TestedVersion is null)
                AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.970f457410a03354", ((object?)(Markup.Escape(preset.Name)) ?? string.Empty), ((object?)(preset.LastVerified) ?? string.Empty)));
        }
        ui.ReviewAndApply(tweaks);
    }

    /// <summary>16.1: per-game NVIDIA profiles; 16.2: Radeon settings when ADLX is available.</summary>
    private void GpuProfilesOffer(IReadOnlyList<InstalledGame> games)
    {
        var discrete = app.Pc.Gpus.Where(gpu => gpu.IsDiscrete).ToArray();
        if (discrete.Any(gpu => gpu.Vendor == GpuVendor.Nvidia) && app.ViewTools.NvidiaProfilesAvailable && games.Any(game => game.Game.Id != "obs") &&
            ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.09ce4e931779e6f6")))
        {
            int? hz = app.Pc.Displays.Count > 0 ? app.Pc.Displays.Max(display => display.MaxHz) : null;
            var cap = hz is > 0 && ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.585e5e0d69fd5ae9", ((object?)(hz) ?? string.Empty)))
                ? FrameCap.For(hz.GetValueOrDefault(), vrr: true, reflex: false) : null;
            ui.ReviewAndApply(NvidiaProfiles.Build(games, cap));
        }
        if (discrete.Any(gpu => gpu.Vendor == GpuVendor.Amd))
        {
            if (app.ViewTools.AmdProfilesAvailable(app))
                ui.ReviewAndApply([AmdProfiles.Competitive()]);
            else
                AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("vendorGpu.adlxManual"))}[/]");
        }
    }

    /// <summary>F19 streaming: bitrate from the measured upload, the Guardian core split and the two-PC checklist.</summary>
    private void StreamingAdvice()
    {
        if (ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.98356cf081f1b4df")))
        {
            try
            {
                var upload = Spin("Medindo o upload...", app.ViewTools.UploadMbps);
                AnsiConsole.MarkupLine($"Upload: [bold]{upload:0.0} Mbps[/] → bitrate sugerido: Twitch [bold]{StreamSettings.SuggestBitrate(upload, "twitch")} kbps[/], " +
                    $"Kick {StreamSettings.SuggestBitrate(upload, "kick")} kbps, YouTube {StreamSettings.SuggestBitrate(upload, "youtube")} kbps " +
                    global::NovaisBoost.Core.Strings.T("legacy.b9edc45a158bc7d5"));
            }
            catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
            {
                AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.91597a98c46c756f", ((object?)(Markup.Escape(error.Message)) ?? string.Empty)));
            }
        }
        if (app.CpuTopology is { } topology && (topology.IsHybrid || topology.HasAsymmetricCache))
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.2acd89547c598489") +
                global::NovaisBoost.Core.Strings.T("legacy.8e201a211f672a5b"));
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.d74a8a9765f57ac4") +
            global::NovaisBoost.Core.Strings.T("legacy.6950101a5c9ad2b2"));
        AnsiConsole.MarkupLine($"[purple]{Markup.Escape(global::NovaisBoost.Core.Strings.T("streaming.profileMetricsTitle"))}[/]");
        AnsiConsole.MarkupLine(Markup.Escape(global::NovaisBoost.Core.Strings.T("streaming.profileMetric.encoder")));
        AnsiConsole.MarkupLine(Markup.Escape(global::NovaisBoost.Core.Strings.T("streaming.profileMetric.obs")));
        AnsiConsole.MarkupLine(Markup.Escape(global::NovaisBoost.Core.Strings.T("streaming.profileMetric.cost")));
    }

    internal static string EncoderAdvice(GpuInfo gpu) => gpu.Vendor switch
    {
        GpuVendor.Nvidia when System.Text.RegularExpressions.Regex.IsMatch(gpu.Name, @"RTX\s?(40|50)") =>
            global::NovaisBoost.Core.Strings.T("legacy.2c90802be8ab8633"),
        GpuVendor.Nvidia => global::NovaisBoost.Core.Strings.T("legacy.49f354cce023d4ec"),
        GpuVendor.Amd => global::NovaisBoost.Core.Strings.T("legacy.713c15aaafae7930"),
        GpuVendor.Intel => "QuickSync AV1 (Arc) ou H.264.",
        _ => global::NovaisBoost.Core.Strings.T("legacy.f1c5c4b783a0f2d4")
    };

    // ------------------------------------------------------------------ [5] Process Guardian
    public void Guardian()
    {
        var guardian = Core.Schedules.Find("guardian");
        var active = app.BootSystem.IsRegistered(guardian);
        var state = active
            ? "[green]" + global::NovaisBoost.Core.Strings.T("guardian.enabled") + "[/]"
            : "[grey]" + global::NovaisBoost.Core.Strings.T("guardian.disabled") + "[/]";
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.a04a8d3887d7d778", ((object?)(state) ?? string.Empty)));
        var priority = app.Settings.GuardianOrDefault.GamePriority;
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.31e238f7af763ee9", ((object?)((priority == PriorityLevel.High ? "Alta" : global::NovaisBoost.Core.Strings.T("legacy.fd85d371db9edd1d"))) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.dac772aa3068aa13", ((object?)(Markup.Escape(Path.Combine(app.DataDirectory, AppSettings.FileName))) ?? string.Empty)));
        AnsiConsole.MarkupLine(ConsoleUi.Item(1, global::NovaisBoost.Core.Strings.T("legacy.d8cf44b80a7f8a1a")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(2, global::NovaisBoost.Core.Strings.T("legacy.5d0c6b2b876355f0")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(3, global::NovaisBoost.Core.Strings.T("legacy.e378a73107fecdcb")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(4, active ? global::NovaisBoost.Core.Strings.T("legacy.b9e9a5109c70abe9") : global::NovaisBoost.Core.Strings.T("legacy.718ff579efea4106")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(5, global::NovaisBoost.Core.Strings.T("legacy.661c86e4618b4212")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(0, "Voltar"));
        switch (ConsoleUi.ReadChoice())
        {
            case "1":
                Processes();
                break;
            case "2":
                Startup();
                break;
            case "3":
                using (var cancel = new CancellationTokenSource())
                {
                    ConsoleCancelEventHandler stop = (_, args) => { args.Cancel = true; cancel.Cancel(); };
                    Console.CancelKeyPress += stop;
                    try
                    {
                        app.Guardian(echo: true).Run(cancel.Token);
                    }
                    finally
                    {
                        Console.CancelKeyPress -= stop;
                    }
                }
                break;
            case "4":
                if (active)
                    app.BootSystem.Remove(guardian);
                else
                    app.BootSystem.Register(guardian);
                AnsiConsole.MarkupLine("[green]Feito.[/]");
                break;
            case "5":
                var forbidden = new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
                }.Where(path => path.Length > 0);
                if (DefenderExclusions.Build(app.Games, forbidden) is { } exclusions)
                    ui.ReviewAndApply([exclusions]);
                else
                    AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.f82c425ca2b8379a"));
                break;
        }
    }

    private void Processes()
    {
        var catalog = new ProcessCatalog(DataCatalog.Processes());
        var rows = app.ViewTools.Processes().Select(process => (ProcessName: process.Name, process.Memory, Entry: catalog.Find(process.Name)))
            .Where(row => row.Entry is { Category: ProcessCategory.Bloat or ProcessCategory.Optional or ProcessCategory.Launcher or ProcessCategory.VirtualMachine })
            .GroupBy(row => row.Entry!.Label)
            .Select(group => (Label: group.Key, Entry: group.First().Entry!, Names: group.Select(row => row.ProcessName).Distinct().ToArray(),
                Count: group.Count(), Memory: group.Sum(row => row.Memory)))
            .OrderByDescending(row => row.Memory).ToArray();

        if (rows.Length == 0)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.5b2d11de3bc2045f"));
            return;
        }
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple)
            .AddColumn("#").AddColumn("Programa").AddColumn("Tipo").AddColumn(new TableColumn("RAM").RightAligned()).AddColumn("Observação");
        for (var index = 0; index < rows.Length; index++)
            table.AddRow((index + 1).ToString(CultureInfo.InvariantCulture), Markup.Escape(rows[index].Label), Category(rows[index].Entry.Category),
                Core.Diagnostics.Gb(rows[index].Memory), $"[grey]{Markup.Escape(rows[index].Entry.Description)}[/]");
        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.38e24898a3608d5f"));

        AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.f11bf837b68051d3"));
        var close = ParseNumbers(Console.ReadLine(), rows.Length);
        if (close.Length == 0 || !ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.3c886f39204cdaf0", ((object?)(close.Length) ?? string.Empty))))
            return;
        foreach (var name in close.SelectMany(index => rows[index].Names))
            app.ViewTools.CloseProcesses(name, app.Log);
        app.Log.Info($"Processos fechados pelo usuário: {string.Join(", ", close.Select(index => rows[index].Label))}.");
        AnsiConsole.MarkupLine("[green]Programas fechados.[/]");
    }

    private void Startup()
    {
        var catalog = new ProcessCatalog(DataCatalog.Processes());
        var entries = app.ViewTools.StartupEntries().Where(entry => entry.Enabled).ToArray();
        app.Measurements.Record(ExistingMetrics.Startup(entries.Length, DateTimeOffset.UtcNow));
        if (entries.Length == 0)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.656baf204e3ec86c"));
            return;
        }
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn("#").AddColumn("Programa").AddColumn("Origem").AddColumn("Avaliação");
        for (var index = 0; index < entries.Length; index++)
        {
            var exe = System.Text.RegularExpressions.Regex.Match(entries[index].Command, @"([^\\/""]+)\.exe", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var entry = exe.Success ? catalog.Find(exe.Groups[1].Value) : null;
            table.AddRow((index + 1).ToString(CultureInfo.InvariantCulture), Markup.Escape(entries[index].Name), Markup.Escape(entries[index].Source),
                entry is null ? "[grey]desconhecido[/]" : $"{Category(entry.Category)} [grey]{Markup.Escape(entry.Label)}[/]");
        }
        AnsiConsole.Write(table);
        AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.6909e7ba23ef05a1"));
        var chosen = ParseNumbers(Console.ReadLine(), entries.Length);
        if (chosen.Length > 0)
            ui.ReviewAndApply([StartupApps.DisableTweak(chosen.Select(index => entries[index]).ToArray())]);
    }

    private static string Category(ProcessCategory category) => category switch
    {
        ProcessCategory.Bloat => "[red]desnecessário[/]",
        ProcessCategory.Launcher => "[yellow]launcher[/]",
        ProcessCategory.VirtualMachine => global::NovaisBoost.Core.Strings.T("legacy.4db305f5d1b76b16"),
        ProcessCategory.Optional => "[blue]opcional[/]",
        ProcessCategory.Communication => "[green]comunicação[/]",
        ProcessCategory.Streaming => "[green]streaming[/]",
        _ => "[grey]sistema[/]"
    };

    // ------------------------------------------------------------------ [6] Cronogramas
    public void Schedules()
    {
        var registered = Core.Schedules.All.ToDictionary(schedule => schedule.Id, app.BootSystem.IsRegistered);
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn("#").AddColumn("Tarefa").AddColumn("Quando").AddColumn("Status");
        for (var index = 0; index < Core.Schedules.All.Count; index++)
        {
            var schedule = Core.Schedules.All[index];
            table.AddRow((index + 1).ToString(CultureInfo.InvariantCulture),
                $"[bold]{Markup.Escape(schedule.Name)}[/]\n[grey]{Markup.Escape(schedule.Description)}[/]", When(schedule),
                registered[schedule.Id] ? "[green]ativa[/]" : "[grey]desligada[/]");
        }
        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.4766c86e4a993a0e", ((object?)(ConsoleUi.Item("A", global::NovaisBoost.Core.Strings.T("legacy.276d66d1fcda45a2"))) ?? string.Empty), ((object?)(ConsoleUi.Item("R", global::NovaisBoost.Core.Strings.T("legacy.aee08de8e9d670c8"))) ?? string.Empty), ((object?)(ConsoleUi.Item("L", global::NovaisBoost.Core.Strings.T("legacy.abaf9cc8f99b932d"))) ?? string.Empty), ((object?)(ConsoleUi.Item(0, "Voltar")) ?? string.Empty)));
        var choice = ConsoleUi.ReadChoice()?.ToUpperInvariant();
        switch (choice)
        {
            case "A":
                foreach (var schedule in Core.Schedules.All.Where(schedule => !registered[schedule.Id]))
                    app.BootSystem.Register(schedule);
                AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.784585f77a54c979"));
                break;
            case "R":
                foreach (var schedule in Core.Schedules.All.Where(schedule => registered[schedule.Id]))
                    app.BootSystem.Remove(schedule);
                AnsiConsole.MarkupLine("[green]Tarefas removidas.[/]");
                break;
            case "L":
                CleanNow();
                break;
            default:
                if (int.TryParse(choice, out var number) && number >= 1 && number <= Core.Schedules.All.Count)
                {
                    var schedule = Core.Schedules.All[number - 1];
                    if (registered[schedule.Id])
                        app.BootSystem.Remove(schedule);
                    else
                        app.BootSystem.Register(schedule);
                    AnsiConsole.MarkupLine("[green]Feito.[/]");
                }
                break;
        }
    }

    private static string When(ScheduleDefinition schedule) => schedule.Trigger switch
    {
        ScheduleTrigger.Logon => "ao entrar no Windows",
        ScheduleTrigger.Daily => global::NovaisBoost.Core.Strings.T("legacy.7b41288898714030", ((object?)(schedule.Time) ?? string.Empty)),
        ScheduleTrigger.Weekly => global::NovaisBoost.Core.Strings.T("legacy.a6035ccb11686302", ((object?)(CultureInfo.GetCultureInfo("pt-BR").DateTimeFormat.GetDayName(schedule.Day ?? DayOfWeek.Friday)) ?? string.Empty), ((object?)(schedule.Time) ?? string.Empty)),
        _ => global::NovaisBoost.Core.Strings.T("legacy.42addd3223c2a075", ((object?)(schedule.DayOfMonth) ?? string.Empty), ((object?)(schedule.Time) ?? string.Empty))
    };

    private void CleanNow()
    {
        var targets = CleanupTargets.Weekly(app.Settings.CleanupOrDefault);
        var preview = Spin("Calculando...", () => app.ViewTools.Clean(targets, dryRun: true, app.Log));
        var table = new Table().Border(TableBorder.Simple).AddColumn("Local").AddColumn(new TableColumn("Arquivos").RightAligned()).AddColumn(new TableColumn("Tamanho").RightAligned());
        foreach (var result in preview.Where(result => result.Files > 0))
            table.AddRow(Markup.Escape(result.Target.Name), result.Files.ToString(CultureInfo.InvariantCulture), Core.Diagnostics.Gb(result.Bytes));
        AnsiConsole.Write(table);
        var total = preview.Sum(result => result.Bytes);
        if (total == 0 || !ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.02a59bf476f85195", ((object?)(Core.Diagnostics.Gb(total)) ?? string.Empty))))
            return;
        var done = Spin("Limpando...", () => app.ViewTools.Clean(targets, dryRun: false, app.Log));
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.622602273242289c", ((object?)(Core.Diagnostics.Gb(done.Sum(result => result.Bytes))) ?? string.Empty), ((object?)(done.Sum(result => result.Skipped)) ?? string.Empty)));
    }

    // ------------------------------------------------------------------ [7] Benchmark
    public void Benchmark()
    {
        AnsiConsole.MarkupLine(ConsoleUi.Item(1, global::NovaisBoost.Core.Strings.T("legacy.5de001a8886d70ba")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(2, global::NovaisBoost.Core.Strings.T("legacy.022c667a66e3799e")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(3, global::NovaisBoost.Core.Strings.T("legacy.c902f21c4b8c13a1")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(4, global::NovaisBoost.Core.Strings.T("legacy.884fb19f905ce7a2")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(5, global::NovaisBoost.Core.Strings.T("legacy.24820b215a84424a")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(6, global::NovaisBoost.Core.Strings.T("legacy.1394bfb19202a841")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(7, global::NovaisBoost.Core.Strings.T("legacy.51cabca39ea74183")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(8, global::NovaisBoost.Core.Strings.T("legacy.8a4bb4e7b17c7ef8")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(0, "Voltar"));
        switch (ConsoleUi.ReadChoice())
        {
            case "1":
                new ProofView(app, ui).Run();
                break;
            case "2":
                KernelLatency();
                break;
            case "3":
                var sample = Spin(global::NovaisBoost.Core.Strings.T("legacy.fddcf986af5be61d"), () => app.ViewTools.Latency(TimeSpan.FromSeconds(20)));
                DrawLatency(sample);
                break;
            case "4":
                CaptureFps();
                break;
            case "5":
                Compare();
                break;
            case "6":
                if (ProofView.LatestReport(app.DataDirectory) is { } report)
                    ProofView.OpenReport(report, app.Log);
                else
                    AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.20c16edad0be020f"));
                break;
            case "7":
                QuickBenchmark();
                break;
            case "8":
                MouseTest();
                break;
        }
    }

    private void RecordAll(IEnumerable<MetricSample> samples)
    {
        foreach (var sample in samples)
            app.Measurements.Record(sample);
    }

    private void MouseTest()
    {
        var usb = app.ViewTools.UsbPolling();
        RecordAll(ExistingMetrics.UsbPolling(usb, DateTimeOffset.UtcNow));
        if (usb.Count > 0)
        {
            var devices = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn(Strings.T("input.device"))
                .AddColumn(Strings.T("input.speed")).AddColumn(new TableColumn(Strings.T("input.interval")).RightAligned());
            foreach (var device in usb)
                devices.AddRow(Markup.Escape(device.Name), device.Speed.ToString(),
                    device.PollingHz is { } hz ? hz.ToString("N0", CultureInfo.GetCultureInfo(Strings.Language)) + " Hz" : "—");
            AnsiConsole.Write(devices);
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("input.intervalHint"))}[/]");
        }
        if (!ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.14d48c522a951d09")))
            return;
        var timestamps = Spin(global::NovaisBoost.Core.Strings.T("legacy.94eae905941a4f72"), () => app.ViewTools.MouseTimestamps(TimeSpan.FromSeconds(5)));
        if (PollingRate.Analyze(timestamps) is not { } result)
        {
            AnsiConsole.MarkupLine("[yellow]Poucos movimentos registrados. Repita mexendo o mouse o tempo todo.[/]");
            return;
        }
        app.Measurements.Record(ExistingMetrics.Polling(result, DateTimeOffset.UtcNow));
        app.Log.Info($"Polling do mouse: {result.AverageHz:0} Hz médio, {result.StabilityPercent:0}% estável, {result.Samples} amostras.");
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.19580313a5afb5d0", ((object?)(result.AverageHz) ?? string.Empty), ((object?)(PollingRate.Nominal(result.AverageHz)) ?? string.Empty)) +
            $"estabilidade: [bold]{result.StabilityPercent:0}%[/]");
        var findings = PollingRate.Evaluate(result, app.Pc.Cpu);
        if (findings.Count == 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.d49926818b30931b"));
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.288ede0988fad61c"));
    }

    private void QuickBenchmark()
    {
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.fa1cae32324e46cf") +
            global::NovaisBoost.Core.Strings.T("legacy.f020db6e6ad73f5e"));
        if (!ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.95d044ae4cf01b74")))
            return;
        var result = Spin(global::NovaisBoost.Core.Strings.T("legacy.64d0efb057900e82"), () => app.ViewTools.QuickBench(Path.Combine(app.DataDirectory, "temp")));
        app.Measurements.Record(ExistingMetrics.QuickBench(result, DateTimeOffset.UtcNow));
        foreach (var sample in ExistingMetrics.QuickBenchStorage(result, DateTimeOffset.UtcNow))
            app.Measurements.Record(sample);
        app.Log.Info($"Teste rápido: CPU 1 núcleo {result.CpuSingleScore:0} MB/s, todos {result.CpuMultiScore:0} MB/s, memória {result.MemoryMbps:0} MB/s, disco {result.DiskMbps:0} MB/s.");
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn("Componente").AddColumn(new TableColumn("Resultado").RightAligned());
        table.AddRow(global::NovaisBoost.Core.Strings.T("legacy.06be50590821ecc5"), $"{result.CpuSingleScore:0} MB/s");
        table.AddRow(global::NovaisBoost.Core.Strings.T("legacy.c8f63bef4440e5d2"), $"{result.CpuMultiScore:0} MB/s");
        table.AddRow(global::NovaisBoost.Core.Strings.T("legacy.ef63a4628354bbda", ((object?)(QuickBench.MemoryClass(app.Pc)) ?? string.Empty)), $"{result.MemoryMbps / 1000:0.0} GB/s");
        table.AddRow(global::NovaisBoost.Core.Strings.T("legacy.82c1434c2991402c", ((object?)(QuickBench.DiskClass(app.Pc) ?? "?") ?? string.Empty)), $"{result.DiskMbps:0} MB/s");
        AnsiConsole.Write(table);
        var findings = QuickBench.Evaluate(result, app.Pc, DataCatalog.Baselines());
        if (findings.Count == 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.f3e7f98a93756892"));
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    private void KernelLatency()
    {
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.9205adfddd609318") +
            global::NovaisBoost.Core.Strings.T("legacy.50c40dce72c90030"));
        if (!ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.95d044ae4cf01b74")))
            return;
        var duration = TimeSpan.FromSeconds(20);
        var report = Spin(global::NovaisBoost.Core.Strings.T("legacy.5377829e0af4751d"), () => app.ViewTools.KernelLatency(
            duration, app.Log, app.Pc.Cpu?.Classification, app.CpuTopology, DataCatalog.Games()));
        RecordAll(ExistingMetrics.DriverLatency(report, DateTimeOffset.UtcNow));
        DrawKernelLatency(report);
    }

    private static void DrawKernelLatency(KernelLatencyReport report)
    {
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).Title(global::NovaisBoost.Core.Strings.T("legacy.1ec93640eeb1ae84"))
            .AddColumn("Driver").AddColumn(new TableColumn(global::NovaisBoost.Core.Strings.T("legacy.cc3ebe9be82861c4")).RightAligned()).AddColumn(new TableColumn(global::NovaisBoost.Core.Strings.T("legacy.d20e1f94d8e90e61")).RightAligned())
            .AddColumn(new TableColumn("Total (ms)").RightAligned()).AddColumn(new TableColumn("Chamadas").RightAligned());
        foreach (var driver in report.ByMax)
        {
            var severity = KernelLatencyAnalysis.Classify(driver.MaxMicroseconds);
            var color = severity switch { Severity.Critical => "red", Severity.Warning => "yellow", _ => "green" };
            table.AddRow($"[{color}]{Markup.Escape(driver.Module)}[/] [grey]({Markup.Escape(Accessibility.Mark(severity))})[/]", driver.MaxDpcMicroseconds.ToString("0", CultureInfo.CurrentCulture),
                driver.MaxIsrMicroseconds.ToString("0", CultureInfo.CurrentCulture), (driver.TotalMicroseconds / 1000).ToString("0.0", CultureInfo.CurrentCulture),
                (driver.DpcCount + driver.IsrCount).ToString("N0", CultureInfo.CurrentCulture));
        }
        AnsiConsole.Write(table);
        var heaviest = report.ByTotal.Take(3).Select(driver => $"{driver.Module} ({driver.TotalMicroseconds / 1000:0.0} ms)");
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.f46e85c758d085d9", ((object?)(report.Events) ?? string.Empty), ((object?)(report.Duration.TotalSeconds) ?? string.Empty), ((object?)(Markup.Escape(string.Join(", ", heaviest))) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.39022639effb7d5b", ((object?)(KernelLatencyAnalysis.WarningMicroseconds) ?? string.Empty), ((object?)(KernelLatencyAnalysis.CriticalMicroseconds) ?? string.Empty)));
        if (report.Scheduling is { } scheduling)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.scheduling", scheduling.ReadyToRunP50Microseconds,
                scheduling.ReadyToRunP99Microseconds, scheduling.MigrationsPerSecond))}[/]");
        if (report.GamePlacement is { } placement)
        {
            var placementLabel = placement.PlacementClass == "x3d-vcache"
                ? Strings.T("kernel.gamePlacementClassVcache") : Strings.T("kernel.gamePlacementClassPcore");
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.gamePlacementObserved", placementLabel))}[/]");
            if (placement.Games.Count > 0)
            {
                var gameTable = new Table().Border(TableBorder.Rounded)
                    .AddColumn(Strings.T("kernel.gamePlacementGame"))
                    .AddColumn(new TableColumn(Strings.T("kernel.gamePlacementSwitches")).RightAligned())
                    .AddColumn(new TableColumn(Strings.T("kernel.gamePlacementOutside")).RightAligned());
                foreach (var game in placement.Games)
                    gameTable.AddRow(Markup.Escape(game.Game), game.ContextSwitches.ToString("N0", CultureInfo.CurrentCulture),
                        game.OutsidePreferredPercent.ToString("0.0", CultureInfo.CurrentCulture) + "%");
                AnsiConsole.Write(gameTable);
            }
            else
                AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.gamePlacementNoGames"))}[/]");
        }
        else
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.gamePlacementUnavailable"))}[/]");
        if (report.GameSaturation is { } saturation)
        {
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.threadSaturationObserved"))}[/]");
            if (saturation.Games.Count > 0)
            {
                var threadTable = new Table().Border(TableBorder.Rounded)
                    .AddColumn(Strings.T("kernel.gamePlacementGame"))
                    .AddColumn(new TableColumn(Strings.T("kernel.threadSaturationCpu")).RightAligned())
                    .AddColumn(new TableColumn(Strings.T("kernel.gamePlacementSwitches")).RightAligned());
                foreach (var game in saturation.Games)
                    threadTable.AddRow(Markup.Escape(game.Game), game.CpuPercent.ToString("0.0", CultureInfo.CurrentCulture) + "%",
                        game.CompletedSlices.ToString("N0", CultureInfo.CurrentCulture));
                AnsiConsole.Write(threadTable);
            }
            else
                AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.threadSaturationUnavailable"))}[/]");
        }
        if (report.UsbController is { } usb)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.usb", usb.Module, usb.MaxMicroseconds))}[/]");
        if (report.Findings.Count == 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.4b1c7fc45fc7a5ec"));
        foreach (var finding in report.Findings)
            AnsiConsole.MarkupLine($"[{(finding.Severity == Severity.Critical ? "red" : "yellow")}]{Markup.Escape(Accessibility.Mark(finding.Severity))}: {Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
        foreach (var driver in report.ByMax.Where(driver => KernelLatencyAnalysis.Classify(driver.MaxMicroseconds) is not null))
            if (KernelLatencyAnalysis.FindHint(driver.Module) is { } hint)
                AnsiConsole.WriteLine(Strings.T("drivers.hintSource", driver.Module, hint.Source.AbsoluteUri));
    }

    private static void DrawLatency(LatencySample sample)
    {
        var grid = new Grid().AddColumn().AddColumn();
        grid.AddRow(global::NovaisBoost.Core.Strings.T("legacy.e98b4794670f9608"), $"{sample.DpcPercent:0.00}% / {sample.DpcPeakPercent:0.00}%");
        grid.AddRow(global::NovaisBoost.Core.Strings.T("legacy.ea7b4abf2cc9f5da"), $"{sample.InterruptPercent:0.00}% / {sample.InterruptPeakPercent:0.00}%");
        grid.AddRow(global::NovaisBoost.Core.Strings.T("legacy.79526d3993e851f4"), sample.DpcPerSecond.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")));
        grid.AddRow(global::NovaisBoost.Core.Strings.T("legacy.0d36062f13c5fe91"), sample.InterruptsPerSecond.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")));
        grid.AddRow(global::NovaisBoost.Core.Strings.T("legacy.2ce55618dd3afdb6"), $"{sample.TimerResolutionMs:0.###} ms");
        AnsiConsole.Write(new Panel(grid).Header(global::NovaisBoost.Core.Strings.T("legacy.259cabb3e377e8b0")).BorderColor(Purple));
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.8bda36c647652aa7"));
        var findings = LatencyRules.Evaluate(sample);
        if (findings.Count == 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.bb8088f9df3fc57c"));
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    internal static void PresentMonMissing(AppServices app) =>
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.02fa25c17bfce7d0", ((object?)(PresentMonTool.Version) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.cb4edeb0de39bbf3") +
            $"[bold]{Markup.Escape(Path.Combine(app.DataDirectory, "tools"))}[/].");

    /// <summary>Game from the detected list, or any executable name typed by the user.</summary>
    internal static (string Exe, string Name)? PickGame(AppServices app)
    {
        var games = app.Games.Where(game => game.Game.Id != "obs").ToArray();
        for (var index = 0; index < games.Length; index++)
            AnsiConsole.MarkupLine(ConsoleUi.Item(index + 1, games[index].Game.Name));
        AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.efd4e1775fbaa5b9"));
        var input = Console.ReadLine()?.Trim() ?? "";
        var (exe, name) = int.TryParse(input, out var number) && number >= 1 && number <= games.Length
            ? (Path.GetFileName(games[number - 1].ExecutablePath), games[number - 1].Game.Name)
            : (input, input);
        return exe.Length == 0 ? null : (exe, name);
    }

    private void CaptureFps()
    {
        var presentMon = NovaisBoost.App.Benchmark.FindPresentMon(app.DataDirectory, app.Log);
        if (presentMon is null)
        {
            PresentMonMissing(app);
            return;
        }
        if (PickGame(app) is not var (exe, name))
            return;
        AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.c3a1574b76cf70d6"));
        var label = Console.ReadLine()?.Trim().ToLowerInvariant() is { Length: > 0 } text ? text : "antes";
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.60fba6f8c9debb19"));
        if (!ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.6f1cd798bc704ea9")))
            return;
        var run = Spin("Capturando quadros...", () => app.ViewTools.Capture(presentMon, exe, name, label, 60, app));
        DrawRun(run);
    }

    internal static void DrawRun(BenchmarkRun run)
    {
        var stats = run.Stats;
        AnsiConsole.MarkupLine($"[bold #C084FC]{Markup.Escape(run.Game)}[/] ({Markup.Escape(run.Label)}): [bold]{stats.AverageFps:0} FPS[/] · " +
            $"frametime p99 {stats.P99FrameTimeMs:0.0} ms · {stats.Stutters} travada(s)");
        foreach (var (metric, value) in new (BenchmarkMetric Metric, double? Value)[]
        {
            (BenchmarkMetric.OnePercentLowFps, stats.OnePercentLowFps),
            (BenchmarkMetric.PointOnePercentLowFps, stats.PointOnePercentLowFps),
            (BenchmarkMetric.OnePercentLowPercentileFps, stats.OnePercentLowPercentileFps),
            (BenchmarkMetric.PointOnePercentLowPercentileFps, stats.PointOnePercentLowPercentileFps)
        })
            if (value is { } fps)
                AnsiConsole.WriteLine($"  {BenchmarkSession.Name(metric)} {fps:0} FPS");
        if (stats.StutterBreakdown is { } stutters)
            AnsiConsole.WriteLine(Strings.T("benchmark.stutters", stutters.Mild, stutters.Moderate, stutters.Severe));
        foreach (var spike in run.SpikeAttributions ?? [])
        {
            var detail = spike.Process is { } process
                ? Strings.T("benchmark.spikeAttribution", spike.FrameIndex + 1, process,
                    (spike.CpuPercent?.ToString("0.0", CultureInfo.GetCultureInfo(Strings.Language)) ?? "—") + "%",
                    spike.IoBytesPerSecond is { } io ? (io / 1_048_576d).ToString("0.00", CultureInfo.GetCultureInfo(Strings.Language)) + " MiB/s" : "—",
                    spike.FrameTimeMs.ToString("0.0", CultureInfo.GetCultureInfo(Strings.Language)))
                : Strings.T("benchmark.spikeAttributionUnavailable", spike.FrameIndex + 1, spike.FrameTimeMs);
            AnsiConsole.MarkupLine($"  [yellow]{Markup.Escape(detail)}[/]");
        }
        if (run.Timeline is { Length: > 1 } timeline)
            AnsiConsole.MarkupLine($"  [#C084FC]{FrameAnalysis.Sparkline(timeline, Math.Clamp(AnsiConsole.Profile.Width - 4, 20, 100))}[/]");
        if (run.Network is { } network)
        {
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("capture.network", network.AveragePingMs, network.JitterMs, network.LossPercent, network.MaxPingMs))}[/]");
            foreach (var finding in CaptureNetwork.Evaluate(network))
                AnsiConsole.MarkupLine($"  [yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
        }
        var details = new List<string>();
        if (stats.Bottleneck != Bottleneck.Unknown)
            details.Add($"gargalo: {BenchmarkReport.Describe(stats.Bottleneck)}");
        if (stats.GpuBusyPercent is { } gpu)
            details.Add(global::NovaisBoost.Core.Strings.T("legacy.b442fe926e3f5c00", ((object?)(gpu) ?? string.Empty)));
        if (stats.AveragePcLatencyMs is { } pcLatency)
            details.Add(global::NovaisBoost.Core.Strings.T("legacy.312708b52d0b1b34", ((object?)(pcLatency) ?? string.Empty)));
        if (stats.AverageClickToPhotonMs is { } click)
            details.Add(global::NovaisBoost.Core.Strings.T("legacy.2429a6859ef9f881", ((object?)(click) ?? string.Empty)));
        if (details.Count > 0)
            AnsiConsole.MarkupLine($"  [grey]{Markup.Escape(string.Join(" · ", details))}[/]");
        if (run.Insights is not { } insights)
            return;
        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("frames.insights", insights.FrameTimeStdDevMs, 100 * insights.FrameTimeCv,
            insights.PacingMs, insights.DroppedFrames?.ToString(CultureInfo.InvariantCulture) ?? "—",
            insights.RenderQueueFrames is { } queue ? queue.ToString("0.0", CultureInfo.GetCultureInfo(Strings.Language)) : "—"))}[/]");
        if (insights.Latency is { } latency)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("frames.latency", latency.GameMs, latency.QueueMs, latency.RenderMs,
                latency.DisplayMs, latency.TotalMs))}[/]");
        var median = insights.Percentiles.FirstOrDefault(point => point.Percentile == 0.5)?.FrameTimeMs ?? stats.AverageFrameTimeMs;
        foreach (var finding in FrameInsightAnalysis.Evaluate(insights, median))
            AnsiConsole.MarkupLine($"  [yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    private void Compare()
    {
        var history = NovaisBoost.App.Benchmark.History(app.DataDirectory);
        var pairs = history.GroupBy(run => run.Game).Select(group => (
                Before: group.LastOrDefault(run => run.Label == "antes"), After: group.LastOrDefault(run => run.Label == "depois")))
            .Where(pair => pair.Before is not null && pair.After is not null).ToArray();
        if (pairs.Length == 0)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.74087a7eac9b2a0d"));
            return;
        }
        foreach (var (before, after) in pairs)
        {
            var table = new Table().Title($"[bold]{Markup.Escape(before!.Game)}[/]").Border(TableBorder.Rounded).BorderColor(Purple)
                .AddColumn("Métrica").AddColumn(new TableColumn("Antes").RightAligned()).AddColumn(new TableColumn("Depois").RightAligned()).AddColumn(new TableColumn("Diferença").RightAligned());
            void Row(string metric, double a, double b, bool higherIsBetter, string format)
            {
                var change = FrameAnalysis.ChangePercent(a, b);
                var good = higherIsBetter ? change >= 0 : change <= 0;
                table.AddRow(metric, a.ToString(format, CultureInfo.InvariantCulture), b.ToString(format, CultureInfo.InvariantCulture),
                    $"[{(good ? "green" : "red")}]{Markup.Escape(Accessibility.Direction(good))} {change:+0.0;-0.0}%[/]");
            }
            void OptionalRow(string metric, double? a, double? b, string format)
            {
                var beforeText = a?.ToString(format, CultureInfo.InvariantCulture) ?? "—";
                var afterText = b?.ToString(format, CultureInfo.InvariantCulture) ?? "—";
                var changeText = a is { } oldValue && b is { } newValue
                    ? FrameAnalysis.ChangePercent(oldValue, newValue).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "%"
                    : "—";
                table.AddRow(Markup.Escape(metric), beforeText, afterText, changeText);
            }
            Row(global::NovaisBoost.Core.Strings.T("legacy.79ad83ecbae94192"), before.Stats.AverageFps, after!.Stats.AverageFps, true, "0");
            Row(BenchmarkSession.Name(BenchmarkMetric.OnePercentLowFps), before.Stats.OnePercentLowFps, after.Stats.OnePercentLowFps, true, "0");
            Row(BenchmarkSession.Name(BenchmarkMetric.PointOnePercentLowFps), before.Stats.PointOnePercentLowFps, after.Stats.PointOnePercentLowFps, true, "0");
            if (before.Stats.OnePercentLowPercentileFps is { } oneBefore && after.Stats.OnePercentLowPercentileFps is { } oneAfter)
                Row(BenchmarkSession.Name(BenchmarkMetric.OnePercentLowPercentileFps), oneBefore, oneAfter, true, "0");
            if (before.Stats.PointOnePercentLowPercentileFps is { } pointBefore && after.Stats.PointOnePercentLowPercentileFps is { } pointAfter)
                Row(BenchmarkSession.Name(BenchmarkMetric.PointOnePercentLowPercentileFps), pointBefore, pointAfter, true, "0");
            Row("Frametime p99 (ms)", before.Stats.P99FrameTimeMs, after.Stats.P99FrameTimeMs, false, "0.0");
            Row("Travadas", before.Stats.Stutters, after.Stats.Stutters, false, "0");
            OptionalRow(Strings.T("benchmark.fpsPerWatt"),
                before.Telemetry?.FirstOrDefault(sample => sample.MetricId == "EN-01")?.Value,
                after.Telemetry?.FirstOrDefault(sample => sample.MetricId == "EN-01")?.Value, "0.00");
            if (before.Stats.StutterBreakdown is { } beforeStutters && after.Stats.StutterBreakdown is { } afterStutters)
            {
                Row(Strings.T("benchmark.mild"), beforeStutters.Mild, afterStutters.Mild, false, "0");
                Row(Strings.T("benchmark.moderate"), beforeStutters.Moderate, afterStutters.Moderate, false, "0");
                Row(Strings.T("benchmark.severe"), beforeStutters.Severe, afterStutters.Severe, false, "0");
            }
            AnsiConsole.Write(table);
        }
    }

    // ------------------------------------------------------------------ [9] Rede
    public void Network()
    {
        AnsiConsole.MarkupLine(ConsoleUi.Item(1, global::NovaisBoost.Core.Strings.T("legacy.44aaa9aee1aa85f3")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(2, global::NovaisBoost.Core.Strings.T("legacy.1bc1a64de4e89f48")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(3, global::NovaisBoost.Core.Strings.T("legacy.cac83a1afe868d01")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(4, global::NovaisBoost.Core.Strings.T("legacy.903bce42ed5869ec")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(5, Strings.T("route.menu")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(6, Strings.T("network.natMenu")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(7, Strings.T("network.wlanCaptureMenu")));
        AnsiConsole.MarkupLine(ConsoleUi.Item(0, "Voltar"));
        switch (ConsoleUi.ReadChoice())
        {
            case "1":
                PingTest();
                break;
            case "2":
                Dns();
                break;
            case "3":
                var tweaks = app.DynamicTweaks.Where(tweak => tweak.Id is "nic-power" or "nic-interrupt-moderation" or "games-qos").ToArray();
                if (tweaks.Length == 0)
                    AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.64510e49b58f6fd6"));
                else
                    ui.ReviewAndApply(tweaks);
                break;
            case "4":
                GameServersPing();
                break;
            case "5":
                RouteTest();
                break;
            case "6":
                NatUpnp();
                break;
            case "7":
                CaptureWlanScans();
                break;
        }
    }

    private void NatUpnp()
    {
        var upnp = Spin(Strings.T("network.natMenu"), app.Network.ReadUpnpNat);
        var stunQueried = ConsoleUi.Confirm(Strings.T("network.stunOptIn"));
        StunMappedEndpoint? mapped = null;
        if (stunQueried)
            mapped = Spin("STUN", () => app.Network.StunMapping("stun.l.google.com", 19302, TimeSpan.FromSeconds(4)));

        var report = new NatUpnpReport(upnp, mapped, stunQueried);
        app.Measurements.Record(ExistingMetrics.NatUpnp(report, DateTimeOffset.UtcNow));
        AnsiConsole.MarkupLine(Markup.Escape(NatUpnpAnalysis.Summary(report)));
        if (mapped is not null)
        {
            var address = mapped.Address.Contains(':', StringComparison.Ordinal) ? $"[{mapped.Address}]" : mapped.Address;
            AnsiConsole.MarkupLine(Markup.Escape(Strings.T("network.stunEndpoint", address, mapped.Port)));
        }
        else if (stunQueried)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("network.stunNoResponse"))}[/]");
        app.Log.Info($"Consulta NAT/UPnP concluída. UPnP disponível: {upnp.Available}; contagem de mapeamentos: {upnp.StaticPortMappingCount?.ToString(CultureInfo.InvariantCulture) ?? "indisponível"}; STUN consultado: {mapped is not null}.");
    }

    private void CaptureWlanScans()
    {
        if (!ConsoleUi.Confirm(Strings.T("network.wlanCaptureConfirm")))
            return;
        WlanScanReport report;
        try
        {
            report = Spin(Strings.T("network.wlanCaptureMenu"), () => app.Network.CaptureWlanScans(
                TimeSpan.FromSeconds(20), DataCatalog.Games(), app.Log));
        }
        catch (Exception error) when (error is UnauthorizedAccessException or InvalidOperationException or
            System.Diagnostics.Tracing.EventSourceException or System.ComponentModel.Win32Exception)
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(error.Message)}[/]");
            return;
        }
        app.Measurements.Record(ExistingMetrics.WlanScans(report, DateTimeOffset.UtcNow));
        if (!report.GameProcessObserved)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("network.wlanNoGame"))}[/]");
        foreach (var finding in report.Findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Detail)} {Markup.Escape(finding.Recommendation)}");
        if (report.ScansDuringGame == 0 && report.GameProcessObserved)
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("network.wlanNoScans"))}[/]");
    }

    /// <summary>F37.2: ICMP traceroute to the closest server of a game, with the segment (home, provider, server) of each hop.</summary>
    private void RouteTest()
    {
        var catalog = DataCatalog.Servers();
        var names = DataCatalog.Games().ToDictionary(game => game.Id, game => game.Name);
        var entry = AnsiConsole.Prompt(new SelectionPrompt<GameServers>().Title(global::NovaisBoost.Core.Strings.T("legacy.11c333d3315f5164"))
            .UseConverter(item => Markup.Escape(names.GetValueOrDefault(item.Game, item.Game))).AddChoices(catalog.Games));
        var host = Spin(Strings.T("route.choosing"), () => entry.ValveSdrAppId is { } appId
            ? app.Network.ClosestValveRelay(appId)
            : entry.Regions.Select(id => catalog.Regions.First(region => region.Id == id))
                .Select(region => (Region: region, Stats: app.Network.Tcp(region.Host, region.Port)))
                .Where(item => item.Stats.Received > 0).OrderBy(item => item.Stats.AverageMs).Select(item => item.Region.Host).FirstOrDefault());
        if (host is null)
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("route.noTarget"))}[/]");
            return;
        }
        TracerouteReport? report;
        try
        {
            report = Spin(Strings.T("route.running", host), () => app.Network.Trace(host));
        }
        catch (InvalidOperationException error)
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(error.Message)}[/]");
            return;
        }
        app.Measurements.Record(ExistingMetrics.Route(report, DateTimeOffset.UtcNow));
        if (report is not { Hops.Count: > 0 })
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("route.noHops"))}[/]");
            return;
        }
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn(Strings.T("route.column.hop")).AddColumn(Strings.T("route.column.address"))
            .AddColumn(Strings.T("route.column.segment")).AddColumn(new TableColumn(Strings.T("route.column.latency")).RightAligned())
            .AddColumn(new TableColumn(Strings.T("route.column.loss")).RightAligned());
        var culture = CultureInfo.GetCultureInfo(Strings.Language);
        for (var index = 0; index < report.Hops.Count; index++)
        {
            var hop = report.Hops[index];
            table.AddRow(hop.Ttl.ToString(CultureInfo.InvariantCulture), Markup.Escape(hop.Address ?? "*"),
                Markup.Escape(Strings.T("route.segment." + TracerouteAnalysis.SegmentId(TracerouteAnalysis.SegmentOf(report, index)))),
                hop.Responded ? hop.AverageMs.ToString("0.0", culture) + " ms" : "—", hop.LossPercent.ToString("0", culture) + "%");
        }
        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine($"[bold]{Markup.Escape(TracerouteAnalysis.Summary(report))}[/]");
        var findings = TracerouteAnalysis.Evaluate(report);
        if (findings.Count == 0)
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("route.healthy"))}[/]");
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Detail)} {Markup.Escape(finding.Recommendation)}");
        app.Log.Info($"Rota até {host} ({entry.Game}): {TracerouteAnalysis.Summary(report)}.");
    }

    /// <summary>F19: latency to the real servers (Valve relays) or to the cloud region each game runs on.</summary>
    private void GameServersPing()
    {
        var catalog = DataCatalog.Servers();
        var names = DataCatalog.Games().ToDictionary(game => game.Id, game => game.Name);
        var entry = AnsiConsole.Prompt(new SelectionPrompt<GameServers>().Title(global::NovaisBoost.Core.Strings.T("legacy.11c333d3315f5164"))
            .UseConverter(item => Markup.Escape(names.GetValueOrDefault(item.Game, item.Game))).AddChoices(catalog.Games));
        var results = Spin(global::NovaisBoost.Core.Strings.T("legacy.507122efa158f10a"), () => entry.ValveSdrAppId is { } appId
            ? app.Network.ValveRelays(appId).Take(8).ToArray()
            : GameServerCatalog.Rank(entry.Regions.Select(id => catalog.Regions.First(region => region.Id == id))
                .Select(region => (region.Name, app.Network.Tcp(region.Host, region.Port)))).ToArray());
        RecordAll(ExistingMetrics.GameServers(results, DateTimeOffset.UtcNow));
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn("Servidor").AddColumn(new TableColumn("Ping").RightAligned())
            .AddColumn(new TableColumn("Jitter").RightAligned()).AddColumn(new TableColumn("Perda").RightAligned());
        foreach (var (name, stats) in results)
            table.AddRow(Markup.Escape(name), stats.Received == 0 ? "-" : $"{stats.AverageMs:0} ms", stats.Received == 0 ? "-" : $"{stats.JitterMs:0.0} ms", $"{stats.LossPercent:0.#}%");
        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(entry.Note)}[/]");
        if (entry.Source is not null)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("servers.source", entry.Source.AbsoluteUri))}[/]");
        app.Log.Info($"Ping de servidores ({entry.Game}): {string.Join("; ", results.Select(item => $"{item.Name} {item.Stats.AverageMs:0} ms"))}.");
    }

    private void PingTest()
    {
        var adapter = app.Network.FindAdapter();
        var gateway = adapter?.Gateway;
        var router = gateway is null ? null : Spin("Medindo o roteador...", () => app.Network.Ping(gateway.ToString(), 20, 100));
        var (idle, loaded, mbps) = Spin("Medindo internet parada e sob carga...", app.Network.Bufferbloat);
        var downloadGrade = NetworkAnalysis.BufferbloatGrade(idle.AverageMs, loaded.AverageMs);
        var upload = Spin(Strings.T("bufferbloat.uploadRunning"), () => app.Network.BufferbloatUpload(idle));
        var uploadGrade = upload is { } up && up.Loaded.Received > 0 ? NetworkAnalysis.BufferbloatGrade(idle.AverageMs, up.Loaded.AverageMs) : null;
        var grade = NetworkAnalysis.WorstGrade(downloadGrade, uploadGrade) ?? downloadGrade;
        var measuredAt = DateTimeOffset.UtcNow;
        if (router is not null)
            RecordAll(ExistingMetrics.Ping(router, "gateway", measuredAt));
        RecordAll(ExistingMetrics.Ping(idle, "1.1.1.1", measuredAt));
        app.Measurements.Record(ExistingMetrics.Bufferbloat(idle, loaded, measuredAt, upload?.Loaded));

        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn("Destino").AddColumn(new TableColumn("Ping").RightAligned())
            .AddColumn(new TableColumn("Jitter").RightAligned()).AddColumn(new TableColumn("Perda").RightAligned());
        if (router is not null)
            table.AddRow($"Roteador ({gateway})", $"{router.AverageMs:0.0} ms", $"{router.JitterMs:0.0} ms", $"{router.LossPercent:0.#}%");
        table.AddRow("Internet (1.1.1.1)", $"{idle.AverageMs:0.0} ms", $"{idle.JitterMs:0.0} ms", $"{idle.LossPercent:0.#}%");
        table.AddRow("Internet sob download", $"{loaded.AverageMs:0.0} ms", $"{loaded.JitterMs:0.0} ms", $"{loaded.LossPercent:0.#}%");
        if (upload is { } measured)
            table.AddRow(Strings.T("bufferbloat.underUpload"), $"{measured.Loaded.AverageMs:0.0} ms", $"{measured.Loaded.JitterMs:0.0} ms", $"{measured.Loaded.LossPercent:0.#}%");
        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine($"Bufferbloat: [bold]{grade}[/] (+{Math.Max(0, loaded.AverageMs - idle.AverageMs):0} ms sob carga) · download medido: {mbps:0} Mbps");
        if (upload is { } result && uploadGrade is not null)
            AnsiConsole.MarkupLine(Markup.Escape(Strings.T("bufferbloat.directions", downloadGrade, Math.Max(0, loaded.AverageMs - idle.AverageMs),
                uploadGrade, Math.Max(0, result.Loaded.AverageMs - idle.AverageMs), result.UploadMbps)));
        if (adapter?.Wireless == true)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.401d8d0721d50909"));
            DrawWifi();
        }
        foreach (var finding in NetworkAnalysis.Evaluate(idle, grade).Concat(router is null ? [] : NetworkAnalysis.Evaluate(router, null)))
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    /// <summary>F37.1: signal, band, channel and neighbours of the connected Wi-Fi adapter, with recommendations.</summary>
    private void DrawWifi()
    {
        var report = Spin(Strings.T("wifi.title"), () => WifiProbe.Read(app.WifiReader));
        app.Measurements.Record(ExistingMetrics.Wifi(report, DateTimeOffset.UtcNow));
        if (report is null)
        {
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("wifi.none"))}[/]");
            return;
        }
        var connection = report.Connection;
        AnsiConsole.MarkupLine($"[bold]{Markup.Escape(Strings.T("wifi.title"))}[/] {Markup.Escape(connection.Ssid)}: " + Markup.Escape(
            Strings.T("wifi.link", connection.Standard, WifiAnalysis.BandName(connection.Band), connection.Channel?.ToString(CultureInfo.InvariantCulture) ?? "?",
                connection.RssiDbm?.ToString(CultureInfo.InvariantCulture) ?? "?",
                (connection.RxMbps ?? connection.TxMbps)?.ToString("0", CultureInfo.InvariantCulture) ?? "?")));
        foreach (var finding in WifiAnalysis.Evaluate(report))
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    private void Dns()
    {
        var adapter = app.Network.FindAdapter();
        var results = Spin("Testando servidores DNS...", () => app.Network.BenchmarkDns(adapter));
        RecordAll(ExistingMetrics.Dns(results, DateTimeOffset.UtcNow));
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn("Servidor").AddColumn("Endereço")
            .AddColumn(new TableColumn("Tempo (mediana)").RightAligned()).AddColumn(new TableColumn("Falhas").RightAligned());
        foreach (var result in results)
            table.AddRow(Markup.Escape(result.Name), result.Server, double.IsInfinity(result.MedianMs) ? "-" : $"{result.MedianMs:0.0} ms", result.Failures.ToString(CultureInfo.InvariantCulture));
        AnsiConsole.Write(table);

        var best = results.Count > 0 ? results[0] : null;
        var current = results.FirstOrDefault(result => result.Name == "Atual");
        var resolver = NetworkTools.PublicResolvers.FirstOrDefault(item => item.Primary == best?.Server);
        if (adapter is null || best is null || resolver.Primary is null || best.Failures > 0 ||
            current is not null && current.MedianMs - best.MedianMs < 5)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.5fc758ce44c72769"));
            return;
        }
        if (!Guid.TryParse(adapter.Id, out var id))
            return;
        ui.ReviewAndApply([NetworkTools.DnsTweak(id, adapter.Name, resolver)]);
    }

    // ------------------------------------------------------------------ helpers
    private static T Spin<T>(string message, Func<T> work)
    {
        T result = default!;
        AnsiConsole.Status().Spinner(Spinner.Known.Dots).SpinnerStyle(new Style(Purple)).Start(message, _ => result = work());
        return result;
    }

    private static int[] ParseNumbers(string? text, int count) =>
        (text ?? "").Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Select(item => int.TryParse(item, out var number) ? number - 1 : -1)
            .Where(index => index >= 0 && index < count).Distinct().ToArray();
}
