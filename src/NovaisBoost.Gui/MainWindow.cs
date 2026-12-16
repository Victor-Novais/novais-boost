using System.Diagnostics;
using System.Globalization;
using System.Security.Principal;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using NovaisBoost.App;
using NovaisBoost.Core;
using static NovaisBoost.Core.Strings;

namespace NovaisBoost.Gui;

/// <summary>One-click flow (F22): Diagnose → Recommended for your PC → Review → Apply → Prove.</summary>
internal sealed class MainWindow : Window
{
    private static readonly string[] TerminalExecutables = ["NOVAIS boost.exe", "NovaisBoost.App.exe"];
    private static readonly IBrush Purple = new SolidColorBrush(Color.Parse("#A855F7"));
    private static readonly IBrush Lilac = new SolidColorBrush(Color.Parse("#C084FC"));
    private static readonly IBrush Grey = new SolidColorBrush(Color.Parse("#9CA3AF"));
    private static readonly IBrush Night = new SolidColorBrush(Color.Parse("#0F0A1A"));

    private readonly bool _isAdmin;
    private readonly int _windowsBuild;
    private readonly GuiActionAvailability _actions;
    private readonly AppServices _app;
    private readonly StackPanel _content = new() { Spacing = 8, Margin = new Thickness(24, 8, 24, 24) };
    private readonly TextBlock _status = new() { Foreground = Grey, Margin = new Thickness(24, 0, 24, 12), TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _supportNotice = new() { Foreground = Brushes.Gold, Margin = new Thickness(24, 0, 24, 8), TextWrapping = TextWrapping.Wrap };
    private readonly List<(CheckBox Box, TweakDefinition Tweak, IReadOnlyList<SettingChange> Changes)> _recommended = [];
    private DiagnosticReport? _report;
    private string? _pcName;

    public MainWindow()
    {
        Title = T("gui.title");
        Width = 1040;
        Height = 760;
        MinWidth = 760;
        Background = Night;

        using var identity = WindowsIdentity.GetCurrent();
        _isAdmin = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        _windowsBuild = Environment.OSVersion.Version.Build;
        _actions = GuiActionPolicy.ForWindowsBuild(_windowsBuild);
        _supportNotice.Text = _actions.RestrictionReason ?? "";
        _supportNotice.IsVisible = _actions.RestrictionReason is not null;
        var owner = identity.User?.Value ?? throw new InvalidOperationException(identity.Name);
        var directory = _isAdmin ? AppStorage.Open() : Path.Combine(Path.GetTempPath(), "NOVAIS boost preview");
        IActionLog log = _isAdmin ? new DailyLog(directory) : new NullLog();
        _app = AppServices.Create(directory, log, owner);
        _pcName = _app.Settings.BetaOrDefault.PcName;
        if (_isAdmin)
        {
            var installation = BetaInstallationIdentity.Ensure(_app.Settings, _app.DataDirectory);
            if (installation.Created)
                _app.Log.Info(T("beta.installationIdCreated"));
        }
        Opened += async (_, _) =>
        {
            await EnsurePcNameAsync();
            if (_isAdmin)
            {
                BuiltInBeta.Apply(_app);
                if (FirstRun.NeedsBetaConsent(_app.Settings))
                    FirstRun.SaveBetaConsent(_app, await BetaReportReviewWindow.Show(this,
                        T("beta.consent.title") + Environment.NewLine + T("beta.consent.receiver", _app.Settings.BetaOrDefault.Endpoint!),
                        T("beta.consent.data")));
            }
            await BetaReportQueue.RetryPendingAsync(_app, BuiltInBeta.ApproveAutomatically);
        };

        var steps = new WrapPanel { Margin = new Thickness(24, 0, 24, 8) };
        steps.Children.Add(Step(T("gui.guided"), GuidedAsync));
        steps.Children.Add(Step(T("gui.diagnose"), DiagnoseAsync));
        steps.Children.Add(Step(T("gui.recommended"), RecommendAsync));
        steps.Children.Add(Step(T("gui.review"), () => { Review(); return Task.CompletedTask; }));
        var apply = Step(T("gui.apply"), ApplyAsync);
        apply.IsEnabled = _actions.CanApply;
        steps.Children.Add(apply);
        steps.Children.Add(Step(T("gui.prove"), () => { Prove(); return Task.CompletedTask; }));
        var revert = Step(T("gui.revertAll"), RevertAllAsync);
        revert.IsEnabled = _actions.CanRevert;
        steps.Children.Add(revert);

        var screens = new WrapPanel { Margin = new Thickness(24, 0, 24, 8) };
        foreach (var screen in GuiScreens.All.Where(screen => screen.Id is not ("diagnostic" or "universal")))
            screens.Children.Add(ScreenStep(screen));

        var layout = new DockPanel();
        var header = Header();
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(steps, Dock.Top);
        DockPanel.SetDock(screens, Dock.Top);
        DockPanel.SetDock(_supportNotice, Dock.Top);
        DockPanel.SetDock(_status, Dock.Bottom);
        layout.Children.Add(header);
        layout.Children.Add(steps);
        layout.Children.Add(screens);
        layout.Children.Add(_supportNotice);
        layout.Children.Add(_status);
        layout.Children.Add(new ScrollViewer { Content = _content });
        Content = layout;
    }

    private static StackPanel Header()
    {
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        title.Children.Add(new TextBlock { Text = "NOVAIS", FontSize = 40, FontWeight = FontWeight.Black, Foreground = Purple });
        title.Children.Add(new TextBlock { Text = "boost", FontSize = 40, FontWeight = FontWeight.Black, Foreground = Brushes.White });
        var panel = new StackPanel { Margin = new Thickness(24, 20, 24, 12) };
        panel.Children.Add(title);
        panel.Children.Add(new TextBlock { Text = T("gui.subtitle"), Foreground = Grey });
        return panel;
    }

    private async Task EnsurePcNameAsync()
    {
        if (!string.IsNullOrWhiteSpace(_pcName))
            return;

        var dialog = new Window
        {
            Width = 460,
            SizeToContent = SizeToContent.Height,
            Title = T("beta.pcNameTitle"),
            Background = Night,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Padding = new Thickness(20)
        };
        var input = new TextBox { Text = T("beta.pcNameSuggested"), MaxLength = PcNamePolicy.MaximumLength };
        var error = new TextBlock { Foreground = Brushes.OrangeRed, TextWrapping = TextWrapping.Wrap };
        var save = new Button { Content = T("beta.pcNameSave"), HorizontalAlignment = HorizontalAlignment.Right };
        save.Click += (_, _) =>
        {
            var name = PcNamePolicy.Normalize(input.Text);
            if (!PcNamePolicy.IsValid(name))
            {
                error.Text = T("beta.pcNameInvalid");
                return;
            }

            _pcName = name;
            if (_isAdmin)
            {
                var settings = _app.Settings;
                (settings with { Beta = settings.BetaOrDefault with { PcName = name } }).Save(_app.DataDirectory);
                _app.Log.Info(T("beta.pcNameSaved"));
            }
            dialog.Close();
        };
        var content = new StackPanel { Spacing = 10 };
        content.Children.Add(new TextBlock { Text = T("beta.pcNamePrompt"), TextWrapping = TextWrapping.Wrap });
        content.Children.Add(input);
        content.Children.Add(error);
        content.Children.Add(save);
        dialog.Content = content;
        await dialog.ShowDialog(this);

        if (_pcName is not null && !_isAdmin)
            _status.Text = T("beta.pcNameSessionOnly");
    }

    internal static bool IsValidPcName(string? value) => PcNamePolicy.IsValid(PcNamePolicy.Normalize(value));

    private Button Step(string text, Func<Task> action)
    {
        return Wire(AccessibleButtonFactory.Create(text), action);
    }

    private Button ScreenStep(GuiScreen screen) => Wire(
        AccessibleButtonFactory.Create(T(screen.MenuKey), T("gui.screen.available")), () => ShowScreenAsync(screen));

    private Button Wire(Button button, Func<Task> action)
    {
        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            try
            {
                await action();
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                _app.Log.Error(error.ToString());
                _status.Text = T("gui.error", error.Message);
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }

    /// <summary>F39.1: diagnosis, recommended plan and review run by themselves; the user only decides to apply (and then to prove).</summary>
    private async Task GuidedAsync()
    {
        await DiagnoseAsync();
        await RecommendAsync();
        Review();
        _status.Text = T("gui.guidedHint", _recommended.Count);
    }

    /// <summary>F39.3: a terminal screen inside the window (same view, as text), or a one-click hand-off to the terminal app.</summary>
    private async Task ShowScreenAsync(GuiScreen screen)
    {
        _content.Children.Clear();
        if (screen.Access == GuiAccess.Terminal)
        {
            _content.Children.Add(new TextBlock { Text = T("gui.screen.terminalOnly", T(screen.MenuKey)), TextWrapping = TextWrapping.Wrap, Foreground = Grey });
            var open = new Button { Content = T("gui.openTerminal"), Margin = new Thickness(0, 8) };
            open.Click += (_, _) => OpenTerminal();
            _content.Children.Add(open);
            return;
        }
        _status.Text = T("gui.analyzing");
        var text = await Task.Run(() => ScreenCapture.Screen(screen.Id, _app) ?? "");
        _content.Children.Add(new SelectableTextBlock { Text = text, FontFamily = new FontFamily("Consolas, Cascadia Mono, monospace"), Foreground = Brushes.White });
        _status.Text = "";
    }

    private async Task DiagnoseAsync()
    {
        _status.Text = T("gui.analyzing");
        _app.Refresh();
        var result = await Task.Run(() =>
        {
            var report = Core.Diagnostics.Evaluate(_app.Pc, DateOnly.FromDateTime(DateTime.Now), _app.Settings.PcOrDefault);
            var community = DiagnosticView.CommunityGains(_app);
            var measurements = ProblemsFound.LocalMeasurements(_app.LocalEvidence);
            return (Report: report, Problems: ProblemsFound.Build(report, measurements, community));
        });
        _report = result.Report;
        var problems = result.Problems;
        _content.Children.Clear();
        _content.Children.Add(new TextBlock { Text = T("gui.score", _report.Score), FontSize = 28, FontWeight = FontWeight.Bold, Foreground = ScoreBrush(_report.Score) });
        _content.Children.Add(new TextBlock { Text = T("gui.findings", problems.Items.Count), Foreground = Grey });
        if (_app.HardwareCoverage.SafeOnly)
            _content.Children.Add(new TextBlock { Text = T("hardware.safeOnly"), TextWrapping = TextWrapping.Wrap });
        _content.Children.Add(new TextBlock { Text = problems.Title, FontWeight = FontWeight.Bold });
        if (problems.Items.Count == 0)
            _content.Children.Add(new TextBlock { Text = problems.EmptyText });
        foreach (var item in problems.Items)
            _content.Children.Add(Card(item.Title, FormatProblem(item), SeverityBrush(item.Severity)));
        if (problems.CommunityEstimates.Count > 0)
            _content.Children.Add(Card(problems.CommunityTitle,
                string.Join(Environment.NewLine, problems.CommunityEstimates.Select(ProblemsFound.CollectiveLabel)), Lilac));
        _status.Text = "";
    }

    internal static string FormatProblem(ProblemFoundItem item) =>
        $"{item.Detail}\n{item.EstimatedImpactText}\n{ProblemsFound.ActionLabel(item)}\n{T("problems.gainColumn")}: {ProblemsFound.GainLabel(item)}";

    private async Task RecommendAsync()
    {
        _status.Text = T("gui.loadingTweaks");
        var found = await Task.Run(() =>
        {
            var avoided = _app.AvoidedTweaks;
            return TweakLevels.Select(_app.AllTweaks, _app.HardwareCoverage.Limit(TweakLevel.Competitive), _app.LocalEvidence, _app.CommunityEvidence)
                .Where(tweak => !avoided.Contains(tweak.Id) && _app.Engine.CheckCompatibility(tweak) is null)
                .Select(tweak => (Tweak: tweak, Changes: Safe(() => _app.Engine.Detect(tweak))))
                .Where(item => item.Changes.Count > 0).ToArray();
        });
        _recommended.Clear();
        _content.Children.Clear();
        if (_app.HardwareCoverage.SafeOnly)
            _content.Children.Add(new TextBlock { Text = T("hardware.safeOnly"), TextWrapping = TextWrapping.Wrap });
        if (found.Length == 0)
            _content.Children.Add(new TextBlock { Text = T("gui.nothingToDo") });
        foreach (var (tweak, changes) in found.OrderBy(item => item.Tweak.Level).ThenBy(item => item.Tweak.Category, StringComparer.CurrentCulture))
        {
            var box = new CheckBox { IsChecked = true, Content = Card(tweak.DisplayName, $"{tweak.Category} · {T("gui.level", (int)tweak.Level + 1)}\n{tweak.DisplayDescription}" +
                (_app.CommunityEvidence.GetValueOrDefault(tweak.Id) is { } shared ? $"\n{Community.Describe(shared)}" : ""), Lilac) };
            box.IsCheckedChanged += (_, _) => UpdateSelection();
            _recommended.Add((box, tweak, changes));
            _content.Children.Add(box);
        }
        UpdateSelection();
    }

    private void UpdateSelection() => _status.Text = T("gui.selected", _recommended.Count(item => item.Box.IsChecked == true));

    private void Review()
    {
        if (_recommended.Count == 0)
        {
            _status.Text = T("gui.diagnoseFirst");
            return;
        }
        _content.Children.Clear();
        _content.Children.Add(new TextBlock { Text = T("gui.changes"), FontWeight = FontWeight.Bold });
        foreach (var (_, tweak, changes) in _recommended.Where(item => item.Box.IsChecked == true))
            _content.Children.Add(Card(tweak.DisplayName, string.Join("\n", changes.Select(change => $"{change.Target}: {change.Current} → {change.Expected}")), Purple));
    }

    private async Task ApplyAsync()
    {
        if (!_actions.CanApply)
        {
            _status.Text = _actions.RestrictionReason ?? T("cli.windowsRequired");
            return;
        }
        var selected = _recommended.Where(item => item.Box.IsChecked == true).ToArray();
        if (selected.Length == 0)
        {
            _status.Text = T("gui.diagnoseFirst");
            return;
        }
        if (!_isAdmin)
        {
            if (await Ask(T("gui.needsAdmin")))
                Relaunch();
            return;
        }
        if (!await Ask(T("gui.confirmApply")))
            return;
        var startedAt = DateTimeOffset.Now;
        var timer = Stopwatch.StartNew();
        var before = await Task.Run(() => Core.Diagnostics.Evaluate(_app.Pc, DateOnly.FromDateTime(DateTime.Now), _app.Settings.PcOrDefault));
        var reviewed = selected.ToDictionary(item => item.Tweak.Id, item => item.Changes);
        var results = await Task.Run(() => _app.Engine.ApplyBatch(selected.Select(item => item.Tweak).ToArray(), reviewed));
        var failed = results.Count(result => result.Error is not null);
        _content.Children.Clear();
        foreach (var result in results)
            _content.Children.Add(Card(result.Tweak.DisplayName, result.Error ?? string.Join("\n", result.Changes.Select(change => $"{change.Target} → {change.Expected}")),
                result.Error is null ? Brushes.LimeGreen : Brushes.OrangeRed));
        string? bootWarning = null;
        var reboot = results.Any(result => result.Error is null && result.Tweak.RequiresReboot);
        if (reboot)
        {
            try
            {
                BootProtection.Arm(_app, _app.Owner);
                _content.Children.Insert(0, new TextBlock { Text = T("gui.reboot"), Foreground = Brushes.Gold });
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
            {
                bootWarning = T("runReport.warning.bootProtection", error.Message);
                _app.Log.Warning(bootWarning);
                _content.Children.Insert(0, new TextBlock { Text = bootWarning, Foreground = Brushes.Gold, TextWrapping = TextWrapping.Wrap });
            }
        }
        _app.Refresh();
        var after = reboot ? null : await Task.Run(() => Core.Diagnostics.Evaluate(_app.Pc, DateOnly.FromDateTime(DateTime.Now), _app.Settings.PcOrDefault));
        timer.Stop();
        var report = RunReportFactory.Create(_app, startedAt, timer.Elapsed, RunReportMode.Apply,
            level: TweakLevel.Competitive, before: before, after: after, results: results,
            warnings: bootWarning is null ? null : [bootWarning]);
        if (RunReportOpinion.HasAppliedAdjustment(report))
            report = report with { TesterOpinion = await AskOpinionAsync() };
        var reportFiles = RunReportFileStore.SaveForApp(_app, report, Path.Combine(_app.DataDirectory, "relatorios"),
            DiagnosticHistoryStore.UserReportsDirectory);
        _content.Children.Add(new TextBlock { Text = T("runReport.saved", reportFiles.Directory), Foreground = Grey, TextWrapping = TextWrapping.Wrap });
        _content.Children.Add(CreateOpenReportButton(reportFiles.Html, OpenReport));
        if (BetaReadiness.Check(_app.Settings) == BetaReadinessState.Ready)
        {
            foreach (var sent in await Task.Run(() => BetaReportQueue.SendPendingNow(_app, BuiltInBeta.ApproveAutomatically)))
                _content.Children.Add(new TextBlock
                {
                    Text = sent.Succeeded ? T("beta.afterRun.sent", sent.RunId ?? "-")
                        : sent.ErrorCode == "server_offline" ? T("beta.server.offline")
                        : T("beta.afterRun.failed", sent.ErrorCode ?? "-"),
                    Foreground = Grey, TextWrapping = TextWrapping.Wrap
                });
        }
        _status.Text = T("gui.applied", results.Count - failed, failed);
        _recommended.Clear();
    }

    internal static Button CreateOpenReportButton(string path, Action<string> openReport)
    {
        var button = AccessibleButtonFactory.Create(T("gui.openReport"));
        button.Command = new OpenReportCommand(path, openReport);
        return button;
    }

    private async Task<RunReportTesterOpinion> AskOpinionAsync()
    {
        var dialog = new Window
        {
            Width = 480,
            SizeToContent = SizeToContent.Height,
            Title = T("gui.opinion.title"),
            Background = Night,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            Padding = new Thickness(20)
        };
        var rating = new ComboBox { ItemsSource = Enumerable.Range(1, 5).Select(value => value.ToString(CultureInfo.InvariantCulture)).ToArray(), SelectedIndex = -1 };
        var comment = new TextBox
        {
            AcceptsReturn = true,
            MaxLength = 500,
            Height = 110,
            TextWrapping = TextWrapping.Wrap,
            Watermark = T("runReport.opinion.commentPrompt")
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        var save = new Button { Content = T("gui.opinion.save") };
        var skip = new Button { Content = T("gui.opinion.skip") };
        buttons.Children.Add(skip);
        buttons.Children.Add(save);
        var panel = new StackPanel { Spacing = 10 };
        panel.Children.Add(new TextBlock { Text = T("gui.opinion.title"), FontWeight = FontWeight.Bold });
        panel.Children.Add(new TextBlock { Text = T("gui.opinion.rating") });
        panel.Children.Add(rating);
        panel.Children.Add(comment);
        panel.Children.Add(buttons);
        dialog.Content = panel;
        save.Click += (_, _) => dialog.Close(RunReportOpinion.Create(
            rating.SelectedIndex is >= 0 and < 5 ? rating.SelectedIndex + 1 : null, comment.Text, TextWriter.Null));
        skip.Click += (_, _) => dialog.Close(new RunReportTesterOpinion(null, null));
        return await dialog.ShowDialog<RunReportTesterOpinion?>(this) ?? new RunReportTesterOpinion(null, null);
    }

    private void OpenReport(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"))
            {
                ArgumentList = { path },
                UseShellExecute = false
            });
            _app.Log.Info(T("gui.reportOpened", path));
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            _app.Log.Warning(error.Message);
            _status.Text = T("gui.error", error.Message);
        }
    }

    private sealed class OpenReportCommand(string path, Action<string> openReport) : ICommand
    {
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => openReport(path);
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }

    private void Prove()
    {
        _content.Children.Clear();
        _content.Children.Add(new TextBlock { Text = T("gui.proveHint"), TextWrapping = TextWrapping.Wrap });
        var open = new Button { Content = T("gui.openTerminal"), Margin = new Thickness(0, 8) };
        open.Click += (_, _) => OpenTerminal();
        _content.Children.Add(open);
    }

    private async Task RevertAllAsync()
    {
        if (!_actions.CanRevert)
        {
            _status.Text = _actions.RestrictionReason ?? T("cli.windowsRequired");
            return;
        }
        if (!_isAdmin)
        {
            if (await Ask(T("gui.needsAdmin")))
                Relaunch();
            return;
        }
        var changes = _app.Engine.RevertAll();
        _content.Children.Clear();
        foreach (var change in changes)
            _content.Children.Add(new TextBlock { Text = $"{change.Target}: {change.Current} → {change.Expected}" });
        if (changes.Count == 0 || !await Ask(T("gui.revertAll") + "?"))
            return;
        await Task.Run(() => _app.Engine.RevertAll(dryRun: false, reviewedChanges: changes));
        _app.Refresh();
        _status.Text = T("gui.reverted");
    }

    private static IReadOnlyList<SettingChange> Safe(Func<IReadOnlyList<SettingChange>> detect)
    {
        try
        {
            return detect();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return [];
        }
    }

    private static void Relaunch()
    {
        if (Environment.ProcessPath is not { } exe)
            return;
        try
        {
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas" });
            Environment.Exit(0);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // UAC cancelled: stay read-only.
        }
    }

    /// <summary>"Prove tweaks" lives in the terminal app next to this exe.</summary>
    private static void OpenTerminal()
    {
        var folder = AppContext.BaseDirectory;
        var terminal = TerminalExecutables.Select(name => Path.Combine(folder, name)).FirstOrDefault(File.Exists);
        if (terminal is not null)
            Process.Start(new ProcessStartInfo(terminal) { UseShellExecute = true });
    }

    private async Task<bool> Ask(string question)
    {
        var answer = false;
        var dialog = new Window { Width = 460, SizeToContent = SizeToContent.Height, Title = T("gui.title"), Background = Night,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, CanResize = false };
        var yes = new Button { Content = T("gui.yes"), Margin = new Thickness(0, 0, 8, 0) };
        var no = new Button { Content = T("gui.no") };
        yes.Click += (_, _) => { answer = true; dialog.Close(); };
        no.Click += (_, _) => dialog.Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        buttons.Children.Add(yes);
        buttons.Children.Add(no);
        var body = new StackPanel { Margin = new Thickness(20) };
        body.Children.Add(new TextBlock { Text = question, TextWrapping = TextWrapping.Wrap });
        body.Children.Add(buttons);
        dialog.Content = body;
        await dialog.ShowDialog(this);
        return answer;
    }

    private static Border Card(string title, string detail, IBrush accent)
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(new TextBlock { Text = title, FontWeight = FontWeight.SemiBold, Foreground = accent, TextWrapping = TextWrapping.Wrap });
        panel.Children.Add(new TextBlock { Text = detail, Foreground = Grey, TextWrapping = TextWrapping.Wrap });
        var card = new Border { Child = panel, Padding = new Thickness(12), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1),
            BorderBrush = accent, Background = new SolidColorBrush(Color.Parse("#1A1229")) };
        AutomationProperties.SetName(card, title);
        AutomationProperties.SetHelpText(card, detail);
        return card;
    }

    private static IBrush SeverityBrush(Severity severity) => severity switch
    {
        Severity.Critical => Brushes.OrangeRed,
        Severity.Warning => Brushes.Gold,
        _ => Lilac
    };

    private static IBrush ScoreBrush(int score) => score >= 80 ? Brushes.LimeGreen : score >= 60 ? Brushes.Gold : Brushes.OrangeRed;
}
