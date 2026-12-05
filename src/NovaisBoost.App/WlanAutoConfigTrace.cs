using System.Diagnostics;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Session;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>In-memory, read-only ETW observation of the local WLAN AutoConfig scan-request event.</summary>
internal static class WlanAutoConfigTrace
{
    private static readonly TimeSpan ProcessPollInterval = TimeSpan.FromMilliseconds(250);
    // Event 14041's keyword mask in the installed Microsoft-Windows-WLAN-AutoConfig manifest.
    private const ulong ScanRequestKeywordMask = 0x2000000000000004;

    public static WlanScanReport Capture(TimeSpan duration, IReadOnlyList<GameDefinition> games, IActionLog log)
    {
        if (duration <= TimeSpan.Zero || duration > TimeSpan.FromMinutes(1))
            throw new ArgumentOutOfRangeException(nameof(duration));
        if (TraceEventSession.IsElevated() != true)
            throw new UnauthorizedAccessException(Strings.T("network.wlanElevationRequired"));

        var executableNames = games.Where(game => game.Id != "obs")
            .SelectMany(game => game.Executables)
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => name is { Length: > 0 })
            .Select(name => name!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var accumulator = new WlanScanAccumulator();
        var initialGameRunning = IsKnownGameRunning(executableNames);
        accumulator.ObserveGameProcess(initialGameRunning);
        var gameRunning = initialGameRunning ? 1 : 0;
        var sessionName = $"NOVAIS boost WLAN {Guid.NewGuid():N}";

        using var session = new TraceEventSession(sessionName) { StopOnDispose = true };
        session.EnableProvider(WlanScanAccumulator.ProviderId, TraceEventLevel.Verbose, ScanRequestKeywordMask);
        log.Info($"Captura WLAN ETW iniciada por {duration.TotalSeconds:0} s; executáveis de jogos do catálogo monitorados, sem salvar arquivo ETL.");

        using var stop = new CancellationTokenSource(duration);
        using var registration = stop.Token.Register(() => session.Stop(noThrow: true));
        var processMonitor = Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                var running = IsKnownGameRunning(executableNames);
                Volatile.Write(ref gameRunning, running ? 1 : 0);
                accumulator.ObserveGameProcess(running);
                if (stop.Token.WaitHandle.WaitOne(ProcessPollInterval))
                    break;
            }
        });

        session.Source.Dynamic.All += traceEvent =>
        {
            if (traceEvent.ProviderGuid == WlanScanAccumulator.ProviderId &&
                (int)traceEvent.ID == WlanScanAccumulator.ScanRequestEventId)
                accumulator.Add(traceEvent.ProviderGuid, (int)traceEvent.ID, Volatile.Read(ref gameRunning) != 0,
                    traceEvent.TimeStampRelativeMSec * 1000);
        };
        try
        {
            session.Source.Process();
        }
        finally
        {
            stop.Cancel();
            processMonitor.GetAwaiter().GetResult();
        }

        var report = accumulator.Build(duration);
        log.Info($"Captura WLAN ETW concluída: {report.ScansDuringGame} evento(s) de solicitação de varredura durante processo de jogo conhecido; coocorrência não indica causa de travada.");
        return report;
    }

    private static bool IsKnownGameRunning(HashSet<string> executableNames)
    {
        Process[] processes;
        try
        {
            processes = Process.GetProcesses();
        }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception or
            NotSupportedException)
        {
            return false;
        }
        var found = false;
        foreach (var process in processes)
        {
            using (process)
            {
                try
                {
                    if (!process.HasExited && executableNames.Contains(process.ProcessName))
                        found = true;
                }
                catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception or
                    NotSupportedException)
                {
                    // The process exited or is inaccessible while the snapshot is being checked.
                }
            }
        }
        return found;
    }
}
