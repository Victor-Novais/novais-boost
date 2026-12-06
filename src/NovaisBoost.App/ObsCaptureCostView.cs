using System.Globalization;
using System.Text.Json;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;

namespace NovaisBoost.App;

internal sealed record ObsCaptureCostOptions(string? GameId, int Rounds, string? ErrorKey)
{
    public static ObsCaptureCostOptions Parse(string[] args)
    {
        var gameId = ReadOnlyCommand.ValueAfter(args, "--obs-custo");
        if (gameId is null)
            return new(null, BenchmarkSession.MinRounds, "obsCost.missingGame");

        var index = Array.FindIndex(args, arg => arg.Equals("--rodadas", StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            return new(gameId, BenchmarkSession.MinRounds, null);
        if (index + 1 >= args.Length || !int.TryParse(args[index + 1], NumberStyles.None, CultureInfo.InvariantCulture, out var rounds) ||
            rounds is < BenchmarkSession.MinRounds or > BenchmarkSession.MaxRounds)
            return new(gameId, BenchmarkSession.MinRounds, "obsCost.badRounds");
        return new(gameId, rounds, null);
    }
}

internal enum ObsCaptureCondition { Stopped, Recording }

internal sealed record ObsCaptureCostReport(string Game, DateTimeOffset CapturedAt, int Rounds, int CaptureSeconds,
    double WarmupSeconds, IReadOnlyList<FrameStats> ObsStopped, IReadOnlyList<FrameStats> ObsRecording,
    ObsCaptureCostResult Result, MetricSample CostMetric);

internal static class ObsCaptureCostView
{
    internal const int CaptureSeconds = 40;

    internal static int Run(AppServices app, string presentMon, string gameId, int rounds)
    {
        var game = app.Games.FirstOrDefault(item => item.Game.Id.Equals(gameId, StringComparison.OrdinalIgnoreCase) && item.Game.Id != "obs");
        if (game is null)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("obsCost.gameMissing", gameId))}[/]");
            return 2;
        }

        AnsiConsole.MarkupLine($"[bold]{Markup.Escape(Strings.T("obsCost.title", game.Game.Name))}[/]");
        AnsiConsole.MarkupLine(Markup.Escape(Strings.T("obsCost.method", BenchmarkSession.MinRounds, BenchmarkSession.MaxRounds,
            CaptureSeconds - BenchmarkSession.WarmupSeconds, BenchmarkSession.WarmupSeconds)));
        AnsiConsole.MarkupLine(Markup.Escape(Strings.T("obsCost.localOnly")));

        (IReadOnlyList<FrameStats> Stopped, IReadOnlyList<FrameStats> Recording)? captures;
        try
        {
            captures = CapturePairs(rounds, (condition, round) =>
            {
                var conditionText = Strings.T(condition == ObsCaptureCondition.Recording ? "obsCost.recording" : "obsCost.stopped");
                AnsiConsole.MarkupLine(Strings.T("obsCost.step", round, rounds, Markup.Escape(conditionText),
                    Markup.Escape(game.Game.Name)));
                if (!ConsoleUi.Confirm(Strings.T("obsCost.confirm")))
                    return null;
                var exe = Path.GetFileName(game.ExecutablePath);
                var label = $"obs-cost-{(condition == ObsCaptureCondition.Recording ? "recording" : "stopped")}-r{round}";
                try
                {
                    return app.ViewTools.Capture(presentMon, exe, game.Game.Name, label, CaptureSeconds, app,
                        BenchmarkSession.WarmupSeconds);
                }
                catch (Exception error) when (error is InvalidOperationException or InvalidDataException or TimeoutException or IOException)
                {
                    app.Log.Warning($"OBS A/B round {round} ({condition}) failed: {error.GetType().Name}.");
                    AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("obsCost.captureFailed", error.GetType().Name))}[/]");
                    return null;
                }
            });
        }
        catch (ArgumentOutOfRangeException)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("obsCost.badRounds"))}[/]");
            return 2;
        }

        if (captures is null)
        {
            AnsiConsole.MarkupLine(Markup.Escape(Strings.T("obsCost.cancelled")));
            return 1;
        }

        var result = ObsCaptureCostAnalysis.Evaluate(captures.Value.Stopped, captures.Value.Recording);
        var timestamp = DateTimeOffset.Now;
        var metric = ObsCaptureCostAnalysis.Sample(result, timestamp);
        Draw(game.Game.Name, result);

        var report = new ObsCaptureCostReport(game.Game.Name, timestamp, rounds, CaptureSeconds,
            BenchmarkSession.WarmupSeconds, captures.Value.Stopped, captures.Value.Recording, result, metric);
        var folder = Path.Combine(app.DataDirectory, "reports");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"obs-cost-{timestamp:yyyyMMdd-HHmmss}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(report, ReportStore.Json));
        app.Log.Info($"OBS local A/B em {game.Game.Name}: custo medido no 1% low {result.CostPercent:0.00}% (IC 95% {result.CiLowCostPercent:0.00}% a {result.CiHighCostPercent:0.00}%).");
        AnsiConsole.MarkupLine(Markup.Escape(Strings.T("obsCost.reportSaved", path)));
        return 0;
    }

    internal static (IReadOnlyList<FrameStats> Stopped, IReadOnlyList<FrameStats> Recording)? CapturePairs(int rounds,
        Func<ObsCaptureCondition, int, BenchmarkRun?> capture)
    {
        if (rounds is < BenchmarkSession.MinRounds or > BenchmarkSession.MaxRounds)
            throw new ArgumentOutOfRangeException(nameof(rounds));
        var stopped = new List<FrameStats>(rounds);
        var recording = new List<FrameStats>(rounds);
        for (var round = 1; round <= rounds; round++)
        {
            var conditions = round % 2 == 1
                ? new[] { ObsCaptureCondition.Stopped, ObsCaptureCondition.Recording }
                : new[] { ObsCaptureCondition.Recording, ObsCaptureCondition.Stopped };
            foreach (var condition in conditions)
            {
                if (capture(condition, round) is not { } run)
                    return null;
                (condition == ObsCaptureCondition.Stopped ? stopped : recording).Add(run.Stats);
            }
        }
        return (stopped, recording);
    }

    private static void Draw(string game, ObsCaptureCostResult result)
    {
        var table = new Table().Title($"[bold]{Markup.Escape(Strings.T("obsCost.resultsTitle", game))}[/]")
            .Border(TableBorder.Rounded).BorderColor(new Color(168, 85, 247))
            .AddColumn(Strings.T("obsCost.metric"))
            .AddColumn(new TableColumn(Strings.T("obsCost.stopped" )).RightAligned())
            .AddColumn(new TableColumn(Strings.T("obsCost.recording" )).RightAligned())
            .AddColumn(new TableColumn(Strings.T("obsCost.delta" )).RightAligned())
            .AddColumn(new TableColumn(Strings.T("obsCost.ci" )).RightAligned());
        foreach (var metric in result.Comparison.Metrics)
        {
            var format = metric.Metric == BenchmarkMetric.P99FrameTimeMs ? "0.0" : "0";
            var label = metric.Metric == BenchmarkMetric.P99FrameTimeMs
                ? Strings.T("obsCost.p99") : BenchmarkSession.Name(metric.Metric);
            table.AddRow(Markup.Escape(label),
                Markup.Escape($"{metric.Before.Mean.ToString(format, CultureInfo.CurrentCulture)} ± {metric.Before.StdDev.ToString(format, CultureInfo.CurrentCulture)}"),
                Markup.Escape($"{metric.After.Mean.ToString(format, CultureInfo.CurrentCulture)} ± {metric.After.StdDev.ToString(format, CultureInfo.CurrentCulture)}"),
                Markup.Escape($"{metric.ChangePercent:+0.0;-0.0;0.0}%"),
                Markup.Escape($"{metric.CiLowPercent:+0.0;-0.0;0.0}% a {metric.CiHighPercent:+0.0;-0.0;0.0}%"));
        }
        AnsiConsole.Write(table);
        var verdict = result.CostVerdict switch
        {
            Verdict.Worse => Strings.T("obsCost.costProven"),
            Verdict.RealGain => Strings.T("obsCost.costNegative"),
            _ => Strings.T("obsCost.noCostProven")
        };
        AnsiConsole.MarkupLine(Markup.Escape(Strings.T("obsCost.summary", result.CostPercent, result.CiLowCostPercent,
            result.CiHighCostPercent, verdict, BenchmarkSession.Resamples)));
    }
}
