using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using NovaisBoost.Core;
using NovaisBoost.App.Telemetry;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class Program
{
    public static string Version { get; } =
        typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "dev";

    public static int Main(string[] args) => Run(args, WindowsProgramHost.Instance);

    /// <summary>
    /// Windows 11 runs every mode. Windows 10 22H2 runs only modes that never change the system (F29.1, pending P-08);
    /// the laboratory is excluded because its A/B runs apply profiles. Older builds run only the doctor.
    /// </summary>
    internal static bool Allows(ReadOnlyMode? mode, int build) => WindowsSupport.Level(build) switch
    {
        WindowsSupportLevel.Full => true,
        WindowsSupportLevel.ReadOnly => mode is ReadOnlyMode.Doctor or ReadOnlyMode.Diagnostic or ReadOnlyMode.Metrics or ReadOnlyMode.Monitor
            or ReadOnlyMode.Simulate or ReadOnlyMode.Repair or ReadOnlyMode.AnalyzeCsv or ReadOnlyMode.Input or ReadOnlyMode.Explain or ReadOnlyMode.ObsCost,
        _ => mode == ReadOnlyMode.Doctor
    };

    internal static int Run(string[] args, IProgramHost host) => Run(args, host, LanguageSetting(host.DefaultDirectory));

    internal static int Run(string[] args, IProgramHost host, string? languageSetting)
    {
        var previousLanguage = Strings.Language;
        Strings.Use(languageSetting);
        try
        {
            return RunConfigured(args, host);
        }
        finally
        {
            Strings.Use(previousLanguage);
        }
    }

    private static int RunConfigured(string[] args, IProgramHost host)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        bool Has(string flag) => args.Contains(flag, StringComparer.OrdinalIgnoreCase);
        var readOnly = ReadOnlyCommand.Parse(args);
        var optimization = readOnly.Mode is ReadOnlyMode.Optimize or ReadOnlyMode.Game;
        var confirmed = optimization && Has("--confirmar");
        if (readOnly.ErrorKey is { } errorKey)
            return CommandError(Strings.T(errorKey), readOnly.Json, 2);

        if (!readOnly.Json && (Has("--versao") || Has("--version")))
        {
            Console.WriteLine($"NOVAIS boost {Version}");
            return 0;
        }
        var background = Has("--guardian") || Has("--tarefa");
        if (!background && !readOnly.Json)
            ConsoleUi.DrawBanner();
        if (!readOnly.Json && (Has("--ajuda") || Has("--help") || Has("/?")))
        {
            Help();
            return 0;
        }
        if (!host.Supports(readOnly.Mode))
            return CommandError(Strings.T("cli.windowsRequired"), readOnly.Json, 1);
        if (readOnly.Mode == ReadOnlyMode.ApplicationTest)
        {
            if (!host.IsSupportedVirtualMachine)
                return CommandError(Strings.T("applicationTest.vmOnly"), readOnly.Json, 1);
            if (!Has("--confirmar"))
            {
                AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("applicationTest.preview"))}[/]");
                return 0;
            }
        }
        if (!readOnly.Json && !background && WindowsSupport.Notice(host.WindowsBuild) is { } windowsNotice)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(windowsNotice)}[/]");

        if (Has("--obs-configurar"))
            return ConfigureObsPassword();

        IActionLog? log = null;
        string? dataDirectoryForReports = null;
        try
        {
            var (isAdmin, owner) = host.Account();

            if (optimization && !confirmed)
            {
                var preview = host.CreateServices(host.PreviewDirectory, new NullLog(), owner, host.DefaultDirectory);
                return OptimizationView.Run(preview, ReadOnlyCommand.ValueAfter(args, "--jogo"), Has("--vrr"), confirm: false, readOnly.Json,
                    host.RunReportsDirectory, host.UserReportsDirectory);
            }

            if (readOnly.Mode == ReadOnlyMode.Monitor)
            {
                if (readOnly.Json)
                    return CommandError(Strings.T("monitor.noJson"), true, 2);
                var options = MonitorOptions.Parse(args);
                if (options.ErrorKey is { } monitorError)
                    return CommandError(Strings.T(monitorError), false, 2);
                return MonitorView.Run(options, new NullLog(), host.DefaultDirectory);
            }
            if (readOnly.Mode == ReadOnlyMode.ObsCost)
            {
                if (readOnly.Json)
                    return CommandError(Strings.T("obsCost.noJson"), true, 2);
                var options = ObsCaptureCostOptions.Parse(args);
                if (options.ErrorKey is { } obsCostError)
                    return CommandError(Strings.T(obsCostError), false, 2);
                var obsCostApp = host.CreateServices(host.UserReportsDirectory, new NullLog(), owner, host.DefaultDirectory);
                var presentMon = Benchmark.FindPresentMon(host.DefaultDirectory, obsCostApp.Log);
                if (presentMon is null)
                    return CommandError(Strings.T("obsCost.presentMonMissing", PresentMonTool.Version), false, 1);
                return ObsCaptureCostView.Run(obsCostApp, presentMon, options.GameId!, options.Rounds);
            }
            if (readOnly.Mode == ReadOnlyMode.Explain)
                return ExplainView.Run(ReadOnlyCommand.ExplainId(args), readOnly.Json, host.CreateServices(host.PreviewDirectory, new NullLog(), owner));
            if (readOnly.Mode == ReadOnlyMode.Input)
            {
                var inputReport = InputReportView.Build(host.CreateServices(host.PreviewDirectory, new NullLog(), owner));
                if (readOnly.Json)
                    ReadOnlyCommand.WriteJson(Console.Out, InputReportView.Json(inputReport));
                else
                    InputReportView.Draw(inputReport);
                return 0;
            }
            if (readOnly.Mode == ReadOnlyMode.Laboratory)
                return LaboratoryView.Run(LaboratoryOptions.Parse(args, readOnly.Json));
            if (readOnly.Mode == ReadOnlyMode.AnalyzeCsv)
            {
                if (ReadOnlyCommand.CsvPath(args) is not { } csvPath || !File.Exists(csvPath))
                    return CommandError(Strings.T("analyze.missingFile"), readOnly.Json, 2);
                var analysis = ReadOnlyCommand.CsvReport(csvPath, FrameAnalysis.DefaultStutterMinimumMs);
                if (readOnly.Json)
                    ReadOnlyCommand.WriteJson(Console.Out, analysis);
                else
                {
                    using var reader = new StreamReader(csvPath);
                    var frames = FrameAnalysis.ReadPresentMonFrames(reader);
                    Views.DrawRun(new BenchmarkRun("CSV", Path.GetFileName(csvPath), DateTimeOffset.Now, FrameAnalysis.Compute(frames), null,
                        FrameAnalysis.Downsample(frames.Select(frame => frame.FrameTimeMs).ToArray(), 600), null,
                        FrameInsightAnalysis.Compute(frames)));
                }
                return 0;
            }
            if (readOnly.Mode == ReadOnlyMode.Metrics)
            {
                var catalog = Core.Telemetry.MetricCatalog.LoadEmbedded();
                if (readOnly.Json)
                    ReadOnlyCommand.WriteJson(Console.Out, MetricsView.Report(catalog));
                else
                    MetricsView.Draw(catalog);
                return 0;
            }
            if (readOnly.Mode == ReadOnlyMode.Doctor)
            {
                var doctor = host.CreateServices(host.PreviewDirectory, new NullLog(), owner);
                var report = Doctor.Evaluate(host.ReadDoctor(isAdmin, doctor), Version);
                if (readOnly.Json)
                    ReadOnlyCommand.WriteJson(Console.Out, report);
                else
                    DoctorView.Draw(report);
                return 0;
            }
            if (readOnly.Mode == ReadOnlyMode.Diagnostic)
            {
                var directory = isAdmin ? host.OpenDirectory() : null;
                log = directory is null ? new NullLog() : new DailyLog(directory);
                var settings = AppSettings.Load(directory ?? host.DefaultDirectory, log).PcOrDefault;
                var services = host.CreateServices(directory ?? host.PreviewDirectory, log, owner, host.DefaultDirectory);
                var probe = services.Probe;
                var reports = directory is null ? null : Path.Combine(directory, "reports");
                var history = reports ?? host.UserReportsDirectory;
                if (readOnly.Json)
                {
                    var pc = probe.Capture();
                    var report = DiagnosticView.Evaluate(pc, log, settings, history);
                    var problemsFound = ProblemsFound.Build(report, ProblemsFound.LocalMeasurements(services.LocalEvidence),
                        DiagnosticView.CommunityGains(services, pc));
                    ReadOnlyCommand.WriteJson(Console.Out, new { pc, report, problemsFound, telemetry = DiagnosticView.Telemetry(pc) });
                }
                else
                {
                    HardwareSnapshot? capturedPc = null;
                    var diagnostic = DiagnosticView.Run(() =>
                    {
                        var pc = probe.Capture();
                        capturedPc = pc;
                        return pc;
                    }, log, reports, settings, history,
                        communityEstimateProvider: pc => DiagnosticView.CommunityGains(services, pc),
                        localMeasurementProvider: _ => ProblemsFound.LocalMeasurements(services.LocalEvidence));
                    if (Has("--html") && capturedPc is { } pc)
                        DiagnosticView.SaveHtml(diagnostic, pc, history,
                            communityEstimates: DiagnosticView.CommunityGains(services, pc),
                            localMeasurements: ProblemsFound.LocalMeasurements(services.LocalEvidence));
                }
                return 0;
            }

            if (readOnly.Mode is ReadOnlyMode.Simulate or ReadOnlyMode.Repair)
            {
                log = new NullLog();
                var preview = host.CreateServices(host.PreviewDirectory, log, owner, host.DefaultDirectory);
                if (readOnly.Mode == ReadOnlyMode.Simulate)
                {
                    var view = new ConsoleUi(preview);
                    if (readOnly.Json)
                        ReadOnlyCommand.WriteJson(Console.Out, view.PreviewReport(readOnly.Level));
                    else
                        view.Preview(readOnly.Level);
                }
                else
                {
                    var startedAt = DateTimeOffset.Now;
                    var before = Core.Diagnostics.Evaluate(preview.Pc, DateOnly.FromDateTime(DateTime.Now), preview.Settings.PcOrDefault);
                    var scan = RepairView.Scan(preview);
                    var duration = DateTimeOffset.Now - startedAt;
                    var history = host.CreateServices(host.DefaultDirectory, log, owner, host.DefaultDirectory);
                    var suggestion = RepairView.FindRecentCrashSuggestion(history);
                    var files = RepairView.SaveRunReport(preview, scan, startedAt, duration, before, before,
                        host.RunReportsDirectory, host.UserReportsDirectory);
                    if (readOnly.Json)
                        ReadOnlyCommand.WriteJson(Console.Out, ReadOnlyCommand.RepairReport(scan, suggestion, files));
                    else
                    {
                        RepairView.Draw(scan, suggestion);
                        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.8651dc1300042a4b"));
                        RunReportFileStore.ShowSaved(files);
                    }
                }
                return 0;
            }

            if (!isAdmin)
                return background ? 1 : host.RequestElevation(args);

            var dataDirectory = host.OpenDirectory();
            dataDirectoryForReports = dataDirectory;
            log = new DailyLog(dataDirectory);

            // 20.4: runs as SYSTEM at startup; the backup belongs to the account recorded when the guard was armed.
            var taskIndex = Array.FindIndex(args, arg => string.Equals(arg, "--tarefa", StringComparison.OrdinalIgnoreCase));
            if (taskIndex >= 0 && taskIndex + 1 < args.Length && args[taskIndex + 1] == "protecao-boot")
                return BootProtection.OnBoot(dataDirectory, log);

            var app = host.CreateServices(dataDirectory, log, owner);
            if (readOnly.Mode == ReadOnlyMode.ApplicationTest)
                return ApplicationTestView.Run(app, readOnly.Json, host.RunReportsDirectory, host.UserReportsDirectory);
            if (Has("--beta-status"))
                return BetaStatusCommand.Run(app, Has("--testar"));
            if (Has("--beta-convite"))
            {
                if (!FirstRun.EnsureTermsAccepted(app))
                    return 2;
                return BetaInvitationCommand.TryRun(args, app) ?? 2;
            }
            if (optimization)
                return OptimizationView.Run(app, ReadOnlyCommand.ValueAfter(args, "--jogo"), Has("--vrr"), confirm: true, readOnly.Json,
                    host.RunReportsDirectory, host.UserReportsDirectory);

            if (Has("--voltar-versao"))
            {
                AnsiConsole.MarkupLine(app.Updater.Rollback(log) ? global::NovaisBoost.Core.Strings.T("legacy.1461f201f197faa0")
                    : global::NovaisBoost.Core.Strings.T("legacy.db7e8052b39128b9"));
                return 0;
            }
            if (Has("--desinstalar"))
            {
                Uninstaller.Run(app, ConsoleUi.Confirm);
                return 0;
            }
            if (CommandLine.TryRun(args, app) is { } code)
                return code;

            if (Has("--guardian"))
            {
                using var stop = new CancellationTokenSource();
                Console.CancelKeyPress += (_, eventArgs) => { eventArgs.Cancel = true; stop.Cancel(); };
                app.Guardian(echo: !Console.IsOutputRedirected).Run(stop.Token);
                return 0;
            }
            var task = Array.FindIndex(args, arg => string.Equals(arg, "--tarefa", StringComparison.OrdinalIgnoreCase));
            if (task >= 0)
                return task + 1 < args.Length ? MaintenanceTasks.Run(args[task + 1], app) : 1;

            log.Info($"NOVAIS boost {Version} iniciado.");
            if (!FirstRun.EnsureTermsAccepted(app))
                return 0;
            FirstRun.EnsurePcName(app);
            FirstRun.EnsureInstallationId(app);
            FirstRun.OfferUpdate(app);
            BuiltInBeta.Apply(app);
            FirstRun.OfferCommunity(app);
            FirstRun.OfferBeta(app);
            BetaReportQueue.RetryPendingAsync(app, BuiltInBeta.ApproveAutomatically).GetAwaiter().GetResult();
            HardwareCard.Draw(app.HardwareSummary());
            var ui = new ConsoleUi(app);
            GuidedSetupView.Run(app, ui, Console.IsInputRedirected, force: Has("--assistente"));
            ui.Run();
            log.Info("NOVAIS boost encerrado.");
            return 0;
        }
        catch (Exception error)
        {
            if (readOnly.Json)
                return CommandError(error.Message, json: true, 1);
            try
            {
                log?.Error(error.ToString());
                ErrorReporter.Report(error, dataDirectoryForReports);
            }
            catch (Exception logError) when (logError is IOException or UnauthorizedAccessException)
            {
                AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.9f6b1c211bb889d9"));
            }
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(error.Message)}[/]");
            return 1;
        }
    }

    private static int CommandError(string error, bool json, int exitCode)
    {
        if (json)
            ReadOnlyCommand.WriteJson(Console.Out, new { error });
        else
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(error)}[/]");
        return exitCode;
    }

    /// <summary>F22: language from settings.json (readable without administrator); "auto" when missing or unreadable.</summary>
    private static string? LanguageSetting(string dataDirectory)
    {
        try
        {
            var path = Path.Combine(dataDirectory, AppSettings.FileName);
            return File.Exists(path) ? AppSettings.Parse(File.ReadAllText(path)).Language : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
    }

    private static void Help()
    {
        var table = new Table().Border(TableBorder.Rounded).AddColumn("Comando").AddColumn(global::NovaisBoost.Core.Strings.T("legacy.4aa71d993b6937ea"));
        table.AddRow(global::NovaisBoost.Core.Strings.T("legacy.8595923633494d77"), global::NovaisBoost.Core.Strings.T("legacy.458187586441d03e"));
        table.AddRow("--diagnostico", global::NovaisBoost.Core.Strings.T("legacy.13fd1e56a441e01d"));
        table.AddRow("--doctor", Markup.Escape(Strings.T("cli.doctorHelp")));
        table.AddRow("--metricas", Markup.Escape(Strings.T("cli.metricsHelp")));
        table.AddRow("--entrada", Markup.Escape(Strings.T("cli.inputHelp")));
        table.AddRow("--assistente", Markup.Escape(Strings.T("cli.guidedHelp")));
        table.AddRow("--beta-convite <arquivo.json>", Markup.Escape(Strings.T("beta.inviteHelp")));
        table.AddRow("--beta-status", Markup.Escape(Strings.T("beta.status.help")));
        table.AddRow("--diagnostico --html", Markup.Escape(Strings.T("cli.htmlHelp")));
        table.AddRow("--explicar [[<id>]]", Markup.Escape(Strings.T("cli.explainHelp")));
        table.AddRow("--analisar-csv <arquivo.csv>", Markup.Escape(Strings.T("cli.analyzeHelp")));
        table.AddRow("--monitor [[--segundos N]] [[--csv arquivo.csv]] [[--obs]]", Markup.Escape(Strings.T("cli.monitorHelp")));
        table.AddRow("--obs-configurar", Markup.Escape(Strings.T("obs.configureHelp")));
        table.AddRow(Markup.Escape("--obs-custo <game-id> [--rodadas N]"), Markup.Escape(Strings.T("obsCost.commandHelp")));
        table.AddRow(Markup.Escape("--laboratorio <cenario> --grupo <id> [--rodadas N] [--json]"), Markup.Escape(Strings.T("cli.labHelp")));
        table.AddRow(Markup.Escape("--teste-aplicacao [--confirmar]"), Markup.Escape(Strings.T("applicationTest.help")));
        table.AddRow("--simular [[--extremo]]", global::NovaisBoost.Core.Strings.T("legacy.9ddb6d844b6f25a1"));
        table.AddRow("--otimizar [[--confirmar]]", Markup.Escape(Strings.T("optimization.help")));
        table.AddRow(global::NovaisBoost.Core.Strings.T("legacy.fe39b94724bcc314"), Markup.Escape(Strings.T("optimization.gameHelp")));
        table.AddRow("--reparar", global::NovaisBoost.Core.Strings.T("legacy.6498b6e0f43ec454"));
        table.AddRow("--json", Markup.Escape(Strings.T("cli.jsonHelp")));
        table.AddRow("--guardian", global::NovaisBoost.Core.Strings.T("legacy.35f0da8170dc4852"));
        table.AddRow("--tarefa <id>", global::NovaisBoost.Core.Strings.T("legacy.9c5f6961f3532954"));
        table.AddRow(global::NovaisBoost.Core.Strings.T("legacy.776ce3e2975accdd"), global::NovaisBoost.Core.Strings.T("legacy.c7a7c54c83b9dc17"));
        table.AddRow("--reverter-tudo --confirmar", global::NovaisBoost.Core.Strings.T("legacy.5412f29f5dbfda59"));
        table.AddRow("--desinstalar", global::NovaisBoost.Core.Strings.T("legacy.9e865d70621f86aa"));
        table.AddRow("--voltar-versao", global::NovaisBoost.Core.Strings.T("legacy.67c8622d1ba7ac15"));
        table.AddRow("--versao", global::NovaisBoost.Core.Strings.T("legacy.c6bc546eeeb5b709"));
        AnsiConsole.Write(table);
    }

    private static int ConfigureObsPassword()
    {
        if (Console.IsInputRedirected)
            return CommandError(Strings.T("obs.configureInteractive"), false, 2);

        AnsiConsole.MarkupLine(Markup.Escape(Strings.T("obs.configurePrompt")));
        var characters = new char[512];
        var length = 0;
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
                break;
            if (key.Key == ConsoleKey.Backspace)
            {
                if (length > 0)
                    characters[--length] = '\0';
                continue;
            }
            if (!char.IsControl(key.KeyChar) && length < characters.Length)
                characters[length++] = key.KeyChar;
        }
        Console.WriteLine();
        if (length == 0)
        {
            Array.Clear(characters);
            try
            {
                new ObsSecretStore(ObsSecretStore.DefaultPath).Delete();
                AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("obs.configureCleared"))}[/]");
                return 0;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return CommandError(Strings.T("obs.configureFailed", error.GetType().Name), false, 1);
            }
        }

        var passwordText = characters.AsSpan(0, length);
        var password = new byte[Encoding.UTF8.GetByteCount(passwordText)];
        _ = Encoding.UTF8.GetBytes(passwordText, password);
        Array.Clear(characters);
        try
        {
            new ObsSecretStore(ObsSecretStore.DefaultPath).Save(password);
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("obs.configureSaved"))}[/]");
            return 0;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or CryptographicException or PlatformNotSupportedException)
        {
            return CommandError(Strings.T("obs.configureFailed", error.GetType().Name), false, 1);
        }
        finally
        {
            System.Security.Cryptography.CryptographicOperations.ZeroMemory(password);
        }
    }

    internal static int RequestElevation(string[] args)
    {
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.e381da78d966b3a6"));
        if (Console.IsInputRedirected || !ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.872bb7073c477cab")))
            return 1;

        var (command, arguments) = Launcher.Command(string.Join(' ', args.Select(arg => $"\"{arg}\"")), hidden: false);
        var info = new ProcessStartInfo(command.Trim('"')) { UseShellExecute = true, Verb = "runas", Arguments = arguments };
        if (command.Contains("\" \"", StringComparison.Ordinal))
        {
            // dotnet "app.dll": split the host from the dll argument.
            var parts = command.Split("\" \"", 2);
            info.FileName = parts[0].Trim('"');
            info.Arguments = $"\"{parts[1].Trim('"')}\" {arguments}";
        }

        try
        {
            using var process = Process.Start(info);
            return 0;
        }
        catch (Win32Exception error) when (error.NativeErrorCode == 1223)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.c3ac6b284120b203"));
            return 1;
        }
    }
}

internal interface IProgramHost
{
    string DefaultDirectory { get; }
    string PreviewDirectory { get; }
    string UserReportsDirectory { get; }
    string RunReportsDirectory => Path.Combine(DefaultDirectory, "relatorios");
    bool Supports(ReadOnlyMode? mode);
    bool IsSupportedVirtualMachine => false;
    /// <summary>Windows build of this PC; the default keeps hosts without one on the Windows 11 path.</summary>
    int WindowsBuild => WindowsSupport.Windows11Build;
    (bool Admin, string Owner) Account();
    string OpenDirectory();
    AppServices CreateServices(string directory, IActionLog log, string owner, string? hardwareSettingsDirectory = null);
    DoctorInput ReadDoctor(bool isAdmin, AppServices app);
    int RequestElevation(string[] args);
}

internal sealed class WindowsProgramHost : IProgramHost
{
    public static readonly WindowsProgramHost Instance = new();
    private WindowsProgramHost() { }

    public string DefaultDirectory => AppStorage.DefaultDirectory;
    public string PreviewDirectory => Path.Combine(Path.GetTempPath(), "NOVAIS boost preview");
    public string UserReportsDirectory => DiagnosticHistoryStore.UserReportsDirectory;
    public int WindowsBuild => Environment.OSVersion.Version.Build;
    public bool Supports(ReadOnlyMode? mode) => OperatingSystem.IsWindows() && Program.Allows(mode, WindowsBuild);
    public bool IsSupportedVirtualMachine => VirtualMachineDetector.Detect();

    public (bool Admin, string Owner) Account()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var admin = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        var owner = identity.User?.Value ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.90cd8f790641f973"));
        return (admin, owner);
    }

    public string OpenDirectory() => AppStorage.Open();
    public AppServices CreateServices(string directory, IActionLog log, string owner, string? hardwareSettingsDirectory = null) =>
        AppServices.Create(directory, log, owner, hardwareSettingsDirectory: hardwareSettingsDirectory);
    public DoctorInput ReadDoctor(bool isAdmin, AppServices app) => DoctorProbe.Capture(isAdmin, app);
    public int RequestElevation(string[] args) => Program.RequestElevation(args);
}
