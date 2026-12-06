using System.Globalization;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace NovaisBoost.App;

internal sealed record MonitorOptions(TimeSpan? Duration, string? CsvPath, string? ErrorKey, bool ObsWebSocketEnabled = false)
{
    internal static MonitorOptions Parse(string[] args)
    {
        TimeSpan? duration = null;
        string? csv = null;
        var obs = args.Contains("--obs", StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < args.Length; index++)
        {
            if (args[index].Equals("--segundos", StringComparison.OrdinalIgnoreCase))
            {
                if (index + 1 >= args.Length || !int.TryParse(args[++index], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ||
                    seconds is < 1 or > 86_400)
                    return new(null, null, "monitor.badDuration");
                duration = TimeSpan.FromSeconds(seconds);
            }
            else if (args[index].Equals("--csv", StringComparison.OrdinalIgnoreCase))
            {
                if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
                    return new(null, null, "monitor.badCsv");
                csv = args[++index];
            }
        }
        return new(duration, csv, null, obs);
    }
}

/// <summary>F34.7: live panel of the native sources ("--monitor"), with an optional CSV log of every reading.</summary>
internal static class MonitorView
{
    internal static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    internal static IReadOnlyList<ITelemetrySource> DefaultSources(bool obsWebSocketEnabled = false) =>
        [new PerfCounterSource(), new MemorySource(), new CpuCoresSource(), new DiskCountersSource(), new GpuEngineSource(),
            new ShaderCacheSource(new WindowsShaderCaches(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))),
            new NvmlSource(), new DxgiSource(), new GameThreadSource(), new EnergyMeterSource(), new EncoderUsageSource(), new AdlxSource(), new IgclSource(),
            new SensorBridgeSource(), new WifiSource(), new ObsWebSocketSource(obsWebSocketEnabled)];

    internal static int Run(MonitorOptions options, IActionLog log, string? dataDirectory = null) =>
        Run(options, MetricCatalog.LoadEmbedded(), DefaultSources(options.ObsWebSocketEnabled), log, TimeProvider.System, KeyPressed, Thread.Sleep,
            AnsiConsole.Profile.Capabilities.Interactive && !Console.IsOutputRedirected, new WindowsBatteryTelemetryReader(),
            new PresentMonLiveFrameRateSampler(Benchmark.FindPresentMon(dataDirectory ?? AppContext.BaseDirectory, log), DataCatalog.Games(), log));

    internal static int Run(MonitorOptions options, MetricCatalog catalog, IEnumerable<ITelemetrySource> sources, IActionLog log,
        TimeProvider clock, Func<bool> stopRequested, Action<TimeSpan> wait, bool live, IBatteryTelemetryReader? batteryReader = null,
        ILiveFrameRateSampler? frameRateSampler = null, Func<IStreamingGpuProcessReader>? streamingGpuProcessReaderFactory = null)
    {
        var sourceList = sources.ToArray();
        var obsSource = sourceList.OfType<IObsStreamStatusProvider>().SingleOrDefault();
        using var host = new TelemetryHost(catalog, sourceList, TelemetryHost.MonitorBudget, log, clock, capacity: 600);
        using var battery = new BatteryTelemetryMonitor(batteryReader ?? new WindowsBatteryTelemetryReader());
        using var frameRate = frameRateSampler ?? new UnavailableFrameRateSampler();
        using var gpuProcessReader = options.ObsWebSocketEnabled
            ? (streamingGpuProcessReaderFactory?.Invoke() ?? new StreamingGpuProcessReader(
                DataCatalog.Games().SelectMany(game => game.Executables).ToArray())) : null;
        using var csv = options.CsvPath is null ? null : OpenCsv(options.CsvPath);
        var written = new Dictionary<(string, string?), DateTimeOffset>();
        var encoderHistory = new Dictionary<string, Queue<MetricSample>>(StringComparer.OrdinalIgnoreCase);
        var streamStatuses = new List<ObsStreamStatus>();
        IReadOnlyList<StreamingGpuProcessReading> gpuProcessReadings = [];
        var sampledObsStatus = DateTimeOffset.MinValue;
        var started = clock.GetTimestamp();
        var ticks = 0;
        host.Start();
        gpuProcessReader?.Start();
        var batteryActive = battery.Start();
        if (options.ObsWebSocketEnabled)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("monitor.obsOptIn"))}[/]");
        if (host.States.Values.All(state => state != TelemetrySourceState.Active))
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("monitor.noSources"))}[/]");
            return 1;
        }

        bool Running() => !stopRequested() && (options.Duration is not { } limit || clock.GetElapsedTime(started) < limit);

        void Tick()
        {
            host.Sample();
            foreach (var series in host.Session.Report(includeStatistics: false).Where(series => series.MetricId == "ST-01"))
                if (series.Latest is { Quality: MetricQuality.Unavailable, Dimension: null })
                    encoderHistory.Clear();
                else if (series.Latest is { Dimension: { } dimension } sample &&
                    (!encoderHistory.TryGetValue(dimension, out var history) || history.Last().Timestamp < sample.Timestamp))
                {
                    if (!encoderHistory.TryGetValue(dimension, out history))
                        encoderHistory.Add(dimension, history = new Queue<MetricSample>(3));
                    if (history.Count == 3)
                        history.Dequeue();
                    history.Enqueue(sample);
                }
            if (obsSource?.LatestStreamStatus is { } streamStatus && streamStatus.Timestamp > sampledObsStatus)
            {
                streamStatuses.Add(streamStatus);
                sampledObsStatus = streamStatus.Timestamp;
            }
            if (gpuProcessReader is not null)
                gpuProcessReadings = gpuProcessReader.Read();
            if (batteryActive)
                battery.Sample();
            LiveFrameRateReading frame;
            try { frame = frameRate.Sample(); }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                log.Warning($"FPS por watt indisponível: a leitura do PresentMon falhou ({error.GetType().Name}).");
                frame = new(null, null);
            }
            host.Session.Record(ExistingMetrics.EnergyEfficiency(frame.FramesPerSecond, battery.Latest, clock.GetUtcNow(), frame.Game));
            ticks++;
            if (csv is not null)
            {
                AppendCsv(csv, host.Session.Report(includeStatistics: false), written);
                if (battery.Latest is { } reading)
                    AppendBatteryCsv(csv, reading, clock.GetUtcNow());
            }
        }

        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("monitor.hint"))}[/]");
        if (live)
        {
            AnsiConsole.Live(Render(catalog, host)).Start(context =>
            {
                while (Running())
                {
                    Tick();
                    context.UpdateTarget(Render(catalog, host, battery.Latest));
                    wait(Interval);
                }
            });
        }
        else
        {
            while (Running())
            {
                Tick();
                wait(Interval);
            }
            AnsiConsole.Write(Render(catalog, host, battery.Latest));
        }

        log.Info($"Monitor: {ticks} leitura(s), fontes {string.Join(", ", host.States.Select(item => $"{item.Key}={item.Value}"))}.");
        var encoderSamples = encoderHistory.Values.SelectMany(history => history).ToArray();
        if (encoderSamples.Length > 0 || streamStatuses.Count > 0 || gpuProcessReadings.Count > 0)
            DrawStreamingFindings(StreamingDiagnostics.Evaluate(encoderSamples, streamStatuses,
                gpuProcessReadings, DataCatalog.Games().SelectMany(game => game.Executables).ToArray()));
        if (options.CsvPath is not null)
            AnsiConsole.MarkupLine(Markup.Escape(Strings.T("monitor.csvSaved", options.CsvPath)));
        return 0;
    }

    internal static void DrawStreamingFindings(IReadOnlyList<Finding> findings)
    {
        AnsiConsole.MarkupLine($"[bold]{Markup.Escape(Strings.T("monitor.streamingFindings"))}[/]");
        if (findings.Count == 0)
        {
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("monitor.noStreamingFindings"))}[/]");
            return;
        }
        foreach (var finding in findings)
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/]");
            AnsiConsole.MarkupLine(Markup.Escape(finding.Detail));
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(finding.Recommendation)}[/]");
        }
    }

    /// <summary>Console.KeyAvailable throws when input is redirected; then only --segundos or Ctrl+C ends the monitor.</summary>
    internal static bool KeyPressed() => !Console.IsInputRedirected && Console.KeyAvailable;

    internal static IRenderable Render(MetricCatalog catalog, TelemetryHost host, BatteryTelemetryReading? battery = null)
    {
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Purple)
            .AddColumn(Strings.T("metrics.area")).AddColumn(Strings.T("metrics.name"))
            .AddColumn(new TableColumn(Strings.T("monitor.now")).RightAligned()).AddColumn(new TableColumn(Strings.T("monitor.mean")).RightAligned())
            .AddColumn(new TableColumn(Strings.T("monitor.min")).RightAligned()).AddColumn(new TableColumn(Strings.T("monitor.max")).RightAligned());
        var rows = host.Session.Report()
            .Select(report => (Report: report, Metric: catalog.Find(report.MetricId)!))
            .OrderBy(row => Array.IndexOf(MetricsView.Areas, row.Metric.Area)).ThenBy(row => row.Report.MetricId, StringComparer.Ordinal);
        foreach (var (report, metric) in rows)
        {
            var name = Strings.T(metric.Name) + (report.Dimension is { } dimension ? $" · {dimension}" : "");
            var statistics = report.Statistics;
            table.AddRow(Markup.Escape(Strings.T("metrics.area." + metric.Area)), Markup.Escape(name),
                Markup.Escape(report.Latest?.Text ?? Format(report.Latest?.Value, metric.Unit)), Markup.Escape(Format(statistics?.Mean, metric.Unit)),
                Markup.Escape(Format(statistics?.Minimum, metric.Unit)), Markup.Escape(Format(statistics?.Maximum, metric.Unit)));
        }
        var states = string.Join(" · ", host.States.Select(item => $"{item.Key}: {item.Value}"));
        var status = new Markup($"[grey]{Markup.Escape(states)}[/]");
        return battery is null ? new Rows(table, status) : new Rows(table, BatteryPanel(battery), status);
    }

    private static Panel BatteryPanel(BatteryTelemetryReading reading)
    {
        var grid = new Grid().AddColumn().AddColumn();
        var source = reading.PowerSource switch
        {
            PowerSource.Ac => Strings.T("notebook.power.ac"),
            PowerSource.Battery => Strings.T("notebook.power.battery"),
            _ => Strings.T("notebook.power.unknown")
        };
        grid.AddRow(Markup.Escape(Strings.T("monitor.battery.source")), Markup.Escape(source));
        grid.AddRow(Markup.Escape(Strings.T("monitor.battery.status")), Markup.Escape(reading.BatteryStatus is { } status ? $"WMI {status}" : "—"));
        grid.AddRow(Markup.Escape(Strings.T("monitor.battery.charge")), Markup.Escape(reading.ChargePercent is { } charge ? $"{charge}%" : "—"));
        grid.AddRow(Markup.Escape(Strings.T("monitor.battery.discharge")), Markup.Escape(reading.DischargeWatts is { } watts ? $"{watts:0.0} W" : "—"));
        grid.AddRow(Markup.Escape(Strings.T("monitor.battery.runtime")), Markup.Escape(reading.EstimatedRuntimeMinutes is { } minutes ? $"{minutes} min" : "—"));
        grid.AddRow(Markup.Escape(Strings.T("monitor.battery.wear")), Markup.Escape(reading.WearPercent is { } wear ? $"{wear:0}%" : "—"));
        grid.AddRow(Markup.Escape(Strings.T("monitor.battery.cycles")), Markup.Escape(reading.CycleCount is { } cycles ? $"{cycles:N0}" : "—"));
        grid.AddRow(Markup.Escape(Strings.T("monitor.battery.sourceApi")), Markup.Escape(reading.Source));
        return new Panel(grid).Header($"[bold]{Markup.Escape(Strings.T("monitor.battery.title"))}[/]").BorderColor(Color.Purple);
    }

    internal static string Format(double? value, string unit)
    {
        if (value is not double number)
            return "—";
        var culture = CultureInfo.GetCultureInfo(Strings.Language);
        return unit switch
        {
            "bytes" => (number / (1L << 30)).ToString("0.00", culture) + " GiB",
            "bytes/s" => (number / (1 << 20)).ToString("0.0", culture) + " MiB/s",
            "bits/s" => (number / 1_000_000).ToString("N0", culture) + " Mbit/s",
            "state" => Strings.T(number > 0 ? "monitor.yes" : "monitor.no"),
            "%" => number.ToString("0.0", culture) + "%",
            "events/s" => number.ToString("N0", culture) + "/s",
            _ => number.ToString(Math.Abs(number) >= 100 ? "0" : "0.##", culture) + " " + unit
        };
    }

    private static StreamWriter OpenCsv(string path)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var writer = new StreamWriter(full, append: false, new System.Text.UTF8Encoding(false)) { AutoFlush = true };
        writer.WriteLine(TelemetrySession.CsvHeader);
        return writer;
    }

    private static void AppendCsv(TextWriter output, IReadOnlyList<MetricSeriesReport> reports, Dictionary<(string, string?), DateTimeOffset> written)
    {
        foreach (var report in reports)
        {
            if (report.Latest is not { } sample || written.TryGetValue((report.MetricId, report.Dimension), out var last) && sample.Timestamp <= last)
                continue;
            written[(report.MetricId, report.Dimension)] = sample.Timestamp;
            output.WriteLine(TelemetrySession.CsvRow(sample));
        }
    }

    private static void AppendBatteryCsv(TextWriter output, BatteryTelemetryReading reading, DateTimeOffset timestamp)
    {
        output.WriteLine(TelemetrySession.CsvRow(new MetricSample("battery.power-source", timestamp, null, reading.Source,
            MetricQuality.Measured, Text: reading.PowerSource.ToString())));
        Write("battery.charge-percent", reading.ChargePercent);
        Write("battery.discharge-watts", reading.DischargeWatts);
        Write("battery.estimated-runtime-minutes", reading.EstimatedRuntimeMinutes);
        Write("battery.status", reading.BatteryStatus);
        Write("battery.wear-percent", reading.WearPercent);
        Write("battery.cycle-count", reading.CycleCount);

        void Write(string id, double? value) => output.WriteLine(TelemetrySession.CsvRow(new MetricSample(id, timestamp, value, reading.Source,
            value.HasValue ? MetricQuality.Measured : MetricQuality.Unavailable)));
    }
}
