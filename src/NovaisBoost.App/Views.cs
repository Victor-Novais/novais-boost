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
            AnsiConsole.MarkupLine("[grey]Nenhum perfil específico para este hardware. A otimização universal já cobre este PC.[/]");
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
            AnsiConsole.MarkupLine("[bold]Checklist de BIOS[/] [grey](o NOVAIS boost não altera a BIOS; confira manualmente)[/]");
            foreach (var item in bios)
                AnsiConsole.MarkupLine($"  [#C084FC]☐[/] {Markup.Escape(item)}");
        }
        foreach (var avoid in app.AvoidedTweaks)
            AnsiConsole.MarkupLine($"[yellow]O ajuste '{Markup.Escape(avoid)}' é bloqueado neste PC pelo perfil de hardware.[/]");

        var recommended = profiles.SelectMany(profile => profile.Tweaks).Distinct().Except(app.AvoidedTweaks).ToHashSet();
        var tweaks = app.AllTweaks.Where(tweak => recommended.Contains(tweak.Id)).ToArray();
        if (tweaks.Length > 0 && ConsoleUi.Confirm("Revisar os ajustes recomendados para este hardware?"))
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
            AnsiConsole.MarkupLine($"[grey]Fonte informada: {known} W ({settings.PcOrDefault.PsuRating}). Para mudar, use Configurações.[/]");
        }
        else if (!Console.IsInputRedirected && ConsoleUi.Confirm("Quer informar a potência da fonte (PSU)? Ajuda a avisar sobre desligamentos e overclock."))
        {
            var watts = AnsiConsole.Prompt(new TextPrompt<int>("Potência em watts (ex.: 650):")
                .Validate(value => value is >= 200 and <= 3000 ? ValidationResult.Success() : ValidationResult.Error("Entre 200 e 3000 W.")));
            var rating = AnsiConsole.Prompt(new SelectionPrompt<PsuRating>().Title("Certificação 80 Plus:")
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
        var games = Spin("Procurando jogos instalados...", () => app.Games);
        if (games.Count == 0)
            AnsiConsole.MarkupLine("[grey]Nenhum jogo conhecido encontrado. Abra o jogo e volte a esta tela para detectá-lo pelo processo.[/]");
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
                AnsiConsole.MarkupLine($"  Opções de inicialização: [bold]{Markup.Escape(launch)}[/]");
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
            AnsiConsole.MarkupLine($"[bold]Streaming com {Markup.Escape(gpu.Name)}:[/] {Markup.Escape(EncoderAdvice(gpu))}");
        if (games.Any(game => game.Game.Id == "obs"))
            StreamingAdvice();

        var tweaks = app.DynamicTweaks.Where(tweak => tweak.Id is "games-gpu-preference" or "games-qos").ToArray();
        if (tweaks.Length > 0 && ConsoleUi.Confirm("Revisar os ajustes para os jogos detectados (GPU dedicada e prioridade de rede)?"))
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
        AnsiConsole.MarkupLine($"[bold]Preset competitivo nos arquivos do jogo:[/] {Markup.Escape(string.Join(", ", found.Select(item => item.Preset.Name)))} " +
            "[grey](o jogo precisa estar fechado; o arquivo inteiro vai para o backup)[/]");
        if (!ConsoleUi.Confirm("Revisar os presets dos jogos?"))
            return;

        int? hz = app.Pc.Displays.Count > 0 ? app.Pc.Displays.Max(display => display.MaxHz) : null;
        bool? vrr = null;
        var tweaks = new List<TweakDefinition>();
        foreach (var (preset, files) in found)
        {
            int? cap = null;
            if (hz is > 0 && preset.Files.Any(file => file.Settings.Any(setting => setting.Value == GamePresets.FrameCapToken)))
            {
                vrr ??= ConsoleUi.Confirm($"Seu monitor ({hz} Hz) usa G-Sync ou FreeSync ligado?");
                cap = FrameCap.For(hz.Value, vrr.Value, preset.Reflex);
                AnsiConsole.MarkupLine(cap is { } value
                    ? $"[grey]{Markup.Escape(preset.Name)}: limite de FPS calculado em {value} (VRR{(preset.Reflex ? " + Reflex" : "")}, {hz} Hz).[/]"
                    : $"[grey]{Markup.Escape(preset.Name)}: sem VRR o limite de FPS do jogo não é alterado.[/]");
            }
            tweaks.AddRange(GamePresets.Build(preset, files, cap));
            if (preset.TestedVersion is null)
                AnsiConsole.MarkupLine($"[grey]{Markup.Escape(preset.Name)}: chaves conferidas em fontes públicas ({preset.LastVerified}), ainda não testadas numa instalação.[/]");
        }
        ui.ReviewAndApply(tweaks);
    }

    /// <summary>16.1: per-game NVIDIA profiles; 16.2: Radeon settings when ADLX is available.</summary>
    private void GpuProfilesOffer(IReadOnlyList<InstalledGame> games)
    {
        var discrete = app.Pc.Gpus.Where(gpu => gpu.IsDiscrete).ToArray();
        if (discrete.Any(gpu => gpu.Vendor == GpuVendor.Nvidia) && app.ViewTools.NvidiaProfilesAvailable && games.Any(game => game.Game.Id != "obs") &&
            ConsoleUi.Confirm("Revisar o perfil de cada jogo no driver NVIDIA (desempenho máximo só no jogo)?"))
        {
            int? hz = app.Pc.Displays.Count > 0 ? app.Pc.Displays.Max(display => display.MaxHz) : null;
            var cap = hz is > 0 && ConsoleUi.Confirm($"Também limitar o FPS pelo driver para o G-Sync ({hz} Hz)? Só para jogos sem limite próprio")
                ? FrameCap.For(hz.Value, vrr: true, reflex: false) : null;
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
        if (ConsoleUi.Confirm("Medir o upload da internet para sugerir o bitrate da transmissão (~10 s, envia 25 MB de dados aleatórios)?"))
        {
            try
            {
                var upload = Spin("Medindo o upload...", app.ViewTools.UploadMbps);
                AnsiConsole.MarkupLine($"Upload: [bold]{upload:0.0} Mbps[/] → bitrate sugerido: Twitch [bold]{StreamSettings.SuggestBitrate(upload, "twitch")} kbps[/], " +
                    $"Kick {StreamSettings.SuggestBitrate(upload, "kick")} kbps, YouTube {StreamSettings.SuggestBitrate(upload, "youtube")} kbps " +
                    "[grey](75% do upload, para sobrar banda para o jogo)[/]");
            }
            catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
            {
                AnsiConsole.MarkupLine($"[yellow]Não foi possível medir o upload: {Markup.Escape(error.Message)}[/]");
            }
        }
        if (app.CpuTopology is { } topology && (topology.IsHybrid || topology.HasAsymmetricCache))
            AnsiConsole.MarkupLine("[grey]Dica: com `guardian.obsCpuSets: true` em settings.json, o Guardian põe o OBS nos E-cores / no CCD sem V-Cache " +
                "durante o jogo, separado dos núcleos do jogo.[/]");
        AnsiConsole.MarkupLine("[bold]Dois PCs ou placa de captura:[/] [grey]PC do jogo sem OBS; placa de captura em porta USB de outro controlador " +
            "(veja o diagnóstico); áudio pelo Voicemeeter ou cabo; no PC do jogo, limite de FPS e G-Sync como sempre — a captura não precisa de V-Sync.[/]");
    }

    internal static string EncoderAdvice(GpuInfo gpu) => gpu.Vendor switch
    {
        GpuVendor.Nvidia when System.Text.RegularExpressions.Regex.IsMatch(gpu.Name, @"RTX\s?(40|50)") =>
            "NVENC AV1 (YouTube) ou NVENC H.264 (Twitch), preset P5/P6, sem impacto perceptível no FPS.",
        GpuVendor.Nvidia => "NVENC H.264, preset P5. Evite x264 na CPU durante o jogo.",
        GpuVendor.Amd => "AMF AV1/HEVC nas RX 7000/9000; AMF H.264 nas mais antigas.",
        GpuVendor.Intel => "QuickSync AV1 (Arc) ou H.264.",
        _ => "Use o codificador da GPU, nunca x264, enquanto joga."
    };

    // ------------------------------------------------------------------ [5] Process Guardian
    public void Guardian()
    {
        var guardian = Core.Schedules.Find("guardian");
        var active = app.BootSystem.IsRegistered(guardian);
        AnsiConsole.MarkupLine($"Início automático com o Windows: {(active ? "[green]ligado[/]" : "[grey]desligado[/]")}");
        var priority = app.Settings.GuardianOrDefault.GamePriority;
        AnsiConsole.MarkupLine($"Prioridade do jogo: [bold]{(priority == PriorityLevel.High ? "Alta" : "Acima do normal")}[/] " +
            $"[grey](para mudar: \"guardian\": {{ \"gamePriority\": \"high\" }} em {Markup.Escape(Path.Combine(app.DataDirectory, AppSettings.FileName))})[/]");
        AnsiConsole.MarkupLine(ConsoleUi.Item(1, "Ver processos que gastam recursos à toa"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(2, "Programas que abrem com o Windows"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(3, "Rodar o Guardian agora nesta janela (Ctrl+C para parar)"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(4, active ? "Desligar o início automático" : "Ligar o início automático"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(5, "Exclusões do Defender para as pastas dos jogos (opcional)"));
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
                    AnsiConsole.MarkupLine("[grey]Nenhuma pasta de jogo detectada.[/]");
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
            AnsiConsole.MarkupLine("[green]Nenhum processo desnecessário conhecido está rodando.[/]");
            return;
        }
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple)
            .AddColumn("#").AddColumn("Programa").AddColumn("Tipo").AddColumn(new TableColumn("RAM").RightAligned()).AddColumn("Observação");
        for (var index = 0; index < rows.Length; index++)
            table.AddRow((index + 1).ToString(CultureInfo.InvariantCulture), Markup.Escape(rows[index].Label), Category(rows[index].Entry.Category),
                Core.Diagnostics.Gb(rows[index].Memory), $"[grey]{Markup.Escape(rows[index].Entry.Description)}[/]");
        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine("[grey]Durante o jogo, o Guardian baixa a prioridade destes programas automaticamente.[/]");

        AnsiConsole.Write("Números para FECHAR agora (Enter para nenhum): ");
        var close = ParseNumbers(Console.ReadLine(), rows.Length);
        if (close.Length == 0 || !ConsoleUi.Confirm($"Fechar {close.Length} programa(s)? Trabalho não salvo neles será perdido."))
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
            AnsiConsole.MarkupLine("[green]Nenhum programa ativo na inicialização.[/]");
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
        AnsiConsole.Write("Números para DESATIVAR na inicialização (Enter para nenhum): ");
        var chosen = ParseNumbers(Console.ReadLine(), entries.Length);
        if (chosen.Length > 0)
            ui.ReviewAndApply([StartupApps.DisableTweak(chosen.Select(index => entries[index]).ToArray())]);
    }

    private static string Category(ProcessCategory category) => category switch
    {
        ProcessCategory.Bloat => "[red]desnecessário[/]",
        ProcessCategory.Launcher => "[yellow]launcher[/]",
        ProcessCategory.VirtualMachine => "[yellow]máquina virtual[/]",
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
        AnsiConsole.MarkupLine($"{ConsoleUi.Item("A", "Ativar todas")}   {ConsoleUi.Item("R", "Remover todas")}   {ConsoleUi.Item("L", "Limpar agora")}   [grey]ou o número para ligar/desligar[/]   {ConsoleUi.Item(0, "Voltar")}");
        var choice = ConsoleUi.ReadChoice()?.ToUpperInvariant();
        switch (choice)
        {
            case "A":
                foreach (var schedule in Core.Schedules.All.Where(schedule => !registered[schedule.Id]))
                    app.BootSystem.Register(schedule);
                AnsiConsole.MarkupLine("[green]Todas as tarefas foram ativadas.[/]");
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
        ScheduleTrigger.Daily => $"todo dia às {schedule.Time:HH\\:mm}",
        ScheduleTrigger.Weekly => $"{CultureInfo.GetCultureInfo("pt-BR").DateTimeFormat.GetDayName(schedule.Day ?? DayOfWeek.Friday)} às {schedule.Time:HH\\:mm}",
        _ => $"dia {schedule.DayOfMonth} às {schedule.Time:HH\\:mm}"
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
        if (total == 0 || !ConsoleUi.Confirm($"Apagar {Core.Diagnostics.Gb(total)} de arquivos temporários?"))
            return;
        var done = Spin("Limpando...", () => app.ViewTools.Clean(targets, dryRun: false, app.Log));
        AnsiConsole.MarkupLine($"[green]{Core.Diagnostics.Gb(done.Sum(result => result.Bytes))} liberados.[/] [grey]{done.Sum(result => result.Skipped)} arquivo(s) em uso foram mantidos.[/]");
    }

    // ------------------------------------------------------------------ [7] Benchmark
    public void Benchmark()
    {
        AnsiConsole.MarkupLine(ConsoleUi.Item(1, "Provar ajustes: teste A/B com estatística (antes × depois de um grupo)"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(2, "Latência de DPC/ISR por driver (µs, ETW) — 20 segundos"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(3, "Carga de DPC/ISR (%) e resolução do timer — 20 segundos"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(4, "Capturar FPS de um jogo (uma rodada)"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(5, "Comparar capturas avulsas antes × depois"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(6, "Abrir o último relatório"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(7, "Teste rápido de gargalo: CPU, memória e disco — 30 segundos"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(8, "Teste de polling do mouse — mexa o mouse por 5 segundos"));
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
                var sample = Spin("Medindo a carga de DPC/ISR por 20 segundos (deixe o PC parado)...", () => app.ViewTools.Latency(TimeSpan.FromSeconds(20)));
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
                    AnsiConsole.MarkupLine("[grey]Nenhum relatório ainda. Rode \"Provar ajustes\" para gerar um.[/]");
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
        if (!ConsoleUi.Confirm("Ao confirmar, mexa o mouse em círculos rápidos por 5 segundos. Começar?"))
            return;
        var timestamps = Spin("Mexa o mouse sem parar...", () => app.ViewTools.MouseTimestamps(TimeSpan.FromSeconds(5)));
        if (PollingRate.Analyze(timestamps) is not { } result)
        {
            AnsiConsole.MarkupLine("[yellow]Poucos movimentos registrados. Repita mexendo o mouse o tempo todo.[/]");
            return;
        }
        app.Measurements.Record(ExistingMetrics.Polling(result, DateTimeOffset.UtcNow));
        app.Log.Info($"Polling do mouse: {result.AverageHz:0} Hz médio, {result.StabilityPercent:0}% estável, {result.Samples} amostras.");
        AnsiConsole.MarkupLine($"Polling medido: [bold]{result.AverageHz:0} Hz[/] (configuração provável: {PollingRate.Nominal(result.AverageHz)} Hz) · " +
            $"estabilidade: [bold]{result.StabilityPercent:0}%[/]");
        var findings = PollingRate.Evaluate(result, app.Pc.Cpu);
        if (findings.Count == 0)
            AnsiConsole.MarkupLine("[green]Polling estável.[/]");
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
        AnsiConsole.MarkupLine("[grey]Acima de 1.000 Hz a medição por mensagens do Windows pode ficar abaixo do real; compare com o software do mouse.[/]");
    }

    private void QuickBenchmark()
    {
        AnsiConsole.MarkupLine("Mede a CPU (1 núcleo e todos), a banda da memória e a leitura do disco do Windows (grava e apaga um arquivo de 1 GB). " +
            "Feche jogos e programas pesados antes.");
        if (!ConsoleUi.Confirm("Começar agora?"))
            return;
        var result = Spin("Medindo CPU, memória e disco (~30 s)...", () => app.ViewTools.QuickBench(Path.Combine(app.DataDirectory, "temp")));
        app.Measurements.Record(ExistingMetrics.QuickBench(result, DateTimeOffset.UtcNow));
        foreach (var sample in ExistingMetrics.QuickBenchStorage(result, DateTimeOffset.UtcNow))
            app.Measurements.Record(sample);
        app.Log.Info($"Teste rápido: CPU 1 núcleo {result.CpuSingleScore:0} MB/s, todos {result.CpuMultiScore:0} MB/s, memória {result.MemoryMbps:0} MB/s, disco {result.DiskMbps:0} MB/s.");
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).AddColumn("Componente").AddColumn(new TableColumn("Resultado").RightAligned());
        table.AddRow("CPU · 1 núcleo (SHA-256)", $"{result.CpuSingleScore:0} MB/s");
        table.AddRow("CPU · todos os núcleos", $"{result.CpuMultiScore:0} MB/s");
        table.AddRow($"Memória ({QuickBench.MemoryClass(app.Pc)})", $"{result.MemoryMbps / 1000:0.0} GB/s");
        table.AddRow($"Disco do Windows ({QuickBench.DiskClass(app.Pc) ?? "?"})", $"{result.DiskMbps:0} MB/s");
        AnsiConsole.Write(table);
        var findings = QuickBench.Evaluate(result, app.Pc, DataCatalog.Baselines());
        if (findings.Count == 0)
            AnsiConsole.MarkupLine("[green]Nenhum componente rendeu muito abaixo do esperado para a classe dele.[/]");
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    private void KernelLatency()
    {
        AnsiConsole.MarkupLine("Grava as chamadas de DPC/ISR de todos os drivers por 20 segundos (somente leitura). " +
            "Para achar o culpado de travadas, deixe tocando um vídeo ou o jogo aberto durante a gravação.");
        if (!ConsoleUi.Confirm("Começar agora?"))
            return;
        var duration = TimeSpan.FromSeconds(20);
        var report = Spin("Gravando DPC/ISR por driver (20 s)...", () => app.ViewTools.KernelLatency(duration, app.Log));
        RecordAll(ExistingMetrics.DriverLatency(report, DateTimeOffset.UtcNow));
        DrawKernelLatency(report);
    }

    private static void DrawKernelLatency(KernelLatencyReport report)
    {
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Purple).Title("[bold]Drivers com a DPC/ISR mais longa[/]")
            .AddColumn("Driver").AddColumn(new TableColumn("Máx. DPC (µs)").RightAligned()).AddColumn(new TableColumn("Máx. ISR (µs)").RightAligned())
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
        AnsiConsole.MarkupLine($"[grey]{report.Events:N0} chamadas em {report.Duration.TotalSeconds:0} s. Mais tempo no total: {Markup.Escape(string.Join(", ", heaviest))}. " +
            $"Alerta acima de {KernelLatencyAnalysis.WarningMicroseconds:0} µs, crítico acima de {KernelLatencyAnalysis.CriticalMicroseconds:0} µs.[/]");
        if (report.Scheduling is { } scheduling)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.scheduling", scheduling.ReadyToRunP50Microseconds,
                scheduling.ReadyToRunP99Microseconds, scheduling.MigrationsPerSecond))}[/]");
        if (report.UsbController is { } usb)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("kernel.usb", usb.Module, usb.MaxMicroseconds))}[/]");
        if (report.Findings.Count == 0)
            AnsiConsole.MarkupLine("[green]Nenhum driver passou de 500 µs: latência de DPC/ISR saudável.[/]");
        foreach (var finding in report.Findings)
            AnsiConsole.MarkupLine($"[{(finding.Severity == Severity.Critical ? "red" : "yellow")}]{Markup.Escape(Accessibility.Mark(finding.Severity))}: {Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
        foreach (var driver in report.ByMax.Where(driver => KernelLatencyAnalysis.Classify(driver.MaxMicroseconds) is not null))
            if (KernelLatencyAnalysis.FindHint(driver.Module) is { } hint)
                AnsiConsole.WriteLine(Strings.T("drivers.hintSource", driver.Module, hint.Source.AbsoluteUri));
    }

    private static void DrawLatency(LatencySample sample)
    {
        var grid = new Grid().AddColumn().AddColumn();
        grid.AddRow("DPC, % da CPU (média / pico)", $"{sample.DpcPercent:0.00}% / {sample.DpcPeakPercent:0.00}%");
        grid.AddRow("Interrupções (ISR), % da CPU (média / pico)", $"{sample.InterruptPercent:0.00}% / {sample.InterruptPeakPercent:0.00}%");
        grid.AddRow("DPCs por segundo", sample.DpcPerSecond.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")));
        grid.AddRow("Interrupções por segundo", sample.InterruptsPerSecond.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")));
        grid.AddRow("Resolução do timer", $"{sample.TimerResolutionMs:0.###} ms");
        AnsiConsole.Write(new Panel(grid).Header("[bold] Carga de DPC/ISR (%) [/]").BorderColor(Purple));
        AnsiConsole.MarkupLine("[grey]Mostra a parte da CPU gasta em DPC/ISR. O tempo de cada driver em µs está na opção 2.[/]");
        var findings = LatencyRules.Evaluate(sample);
        if (findings.Count == 0)
            AnsiConsole.MarkupLine("[green]Carga de DPC/ISR saudável.[/]");
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    internal static void PresentMonMissing(AppServices app) =>
        AnsiConsole.MarkupLine($"[yellow]PresentMon não encontrado.[/] O pacote do NOVAIS boost traz o PresentMon {PresentMonTool.Version} na pasta " +
            $"[bold]tools[/] ao lado do exe; reinstale o pacote completo. Também vale copiar o PresentMon (console) para " +
            $"[bold]{Markup.Escape(Path.Combine(app.DataDirectory, "tools"))}[/].");

    /// <summary>Game from the detected list, or any executable name typed by the user.</summary>
    internal static (string Exe, string Name)? PickGame(AppServices app)
    {
        var games = app.Games.Where(game => game.Game.Id != "obs").ToArray();
        for (var index = 0; index < games.Length; index++)
            AnsiConsole.MarkupLine(ConsoleUi.Item(index + 1, games[index].Game.Name));
        AnsiConsole.Write("Número do jogo ou nome do executável (ex.: cs2.exe): ");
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
        AnsiConsole.Write("Rótulo [[antes/depois]] (padrão: antes): ");
        var label = Console.ReadLine()?.Trim().ToLowerInvariant() is { Length: > 0 } text ? text : "antes";
        AnsiConsole.MarkupLine("Abra o jogo e entre numa partida/cena repetível. A captura dura 60 segundos.");
        if (!ConsoleUi.Confirm("Começar a captura agora?"))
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
            details.Add($"GPU ocupada {gpu:0}% do quadro");
        if (stats.AveragePcLatencyMs is { } pcLatency)
            details.Add($"latência do PC {pcLatency:0.0} ms");
        if (stats.AverageClickToPhotonMs is { } click)
            details.Add($"clique até a tela {click:0.0} ms");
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
            AnsiConsole.MarkupLine("[grey]Faça uma captura 'antes' e outra 'depois' do mesmo jogo para comparar.[/]");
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
            Row("FPS médio", before.Stats.AverageFps, after!.Stats.AverageFps, true, "0");
            Row(BenchmarkSession.Name(BenchmarkMetric.OnePercentLowFps), before.Stats.OnePercentLowFps, after.Stats.OnePercentLowFps, true, "0");
            Row(BenchmarkSession.Name(BenchmarkMetric.PointOnePercentLowFps), before.Stats.PointOnePercentLowFps, after.Stats.PointOnePercentLowFps, true, "0");
            if (before.Stats.OnePercentLowPercentileFps is { } oneBefore && after.Stats.OnePercentLowPercentileFps is { } oneAfter)
                Row(BenchmarkSession.Name(BenchmarkMetric.OnePercentLowPercentileFps), oneBefore, oneAfter, true, "0");
            if (before.Stats.PointOnePercentLowPercentileFps is { } pointBefore && after.Stats.PointOnePercentLowPercentileFps is { } pointAfter)
                Row(BenchmarkSession.Name(BenchmarkMetric.PointOnePercentLowPercentileFps), pointBefore, pointAfter, true, "0");
            Row("Frametime p99 (ms)", before.Stats.P99FrameTimeMs, after.Stats.P99FrameTimeMs, false, "0.0");
            Row("Travadas", before.Stats.Stutters, after.Stats.Stutters, false, "0");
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
        AnsiConsole.MarkupLine(ConsoleUi.Item(1, "Teste de ping, jitter, perda e bufferbloat (~30 s, usa a internet)"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(2, "Achar o DNS mais rápido"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(3, "Ajustes da placa de rede e QoS"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(4, "Ping até os servidores dos jogos (CS2, Fortnite, Apex...)"));
        AnsiConsole.MarkupLine(ConsoleUi.Item(5, Strings.T("route.menu")));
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
                    AnsiConsole.MarkupLine("[green]A placa de rede já está ajustada.[/]");
                else
                    ui.ReviewAndApply(tweaks);
                break;
            case "4":
                GameServersPing();
                break;
            case "5":
                RouteTest();
                break;
        }
    }

    /// <summary>F37.2: ICMP traceroute to the closest server of a game, with the segment (home, provider, server) of each hop.</summary>
    private void RouteTest()
    {
        var catalog = DataCatalog.Servers();
        var names = DataCatalog.Games().ToDictionary(game => game.Id, game => game.Name);
        var entry = AnsiConsole.Prompt(new SelectionPrompt<GameServers>().Title("Qual jogo?")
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
        var entry = AnsiConsole.Prompt(new SelectionPrompt<GameServers>().Title("Qual jogo?")
            .UseConverter(item => Markup.Escape(names.GetValueOrDefault(item.Game, item.Game))).AddChoices(catalog.Games));
        var results = Spin("Medindo a latência até os servidores...", () => entry.ValveSdrAppId is { } appId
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
            AnsiConsole.MarkupLine("[yellow]Você está no Wi-Fi. Para jogar competitivo, use cabo.[/]");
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
            AnsiConsole.MarkupLine("[green]Seu DNS atual já está entre os mais rápidos.[/]");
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
