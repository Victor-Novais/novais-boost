using System.Diagnostics;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

internal interface IStreamingGpuProcessReader : IDisposable
{
    bool Start();
    IReadOnlyList<StreamingGpuProcessReading> Read();
}

/// <summary>Read-only PID/adapter GPU engine attribution for OBS and catalogued games.</summary>
internal sealed class StreamingGpuProcessReader(IReadOnlyCollection<string> gameExecutables, IPdhApi? api = null,
    Func<IReadOnlyList<StreamingProcessInfo>>? processSnapshot = null)
    : IStreamingGpuProcessReader
{
    internal const string Engines = @"\GPU Engine(*)\Utilization Percentage";
    private PdhCounterQuery? _query;

    public bool Start()
    {
        Stop();
        _query = PdhCounterQuery.Open([Engines], api);
        return _query is not null;
    }

    public IReadOnlyList<StreamingGpuProcessReading> Read()
    {
        if (_query?.Collect() != true)
            return [];
        var counters = _query.ReadArray(Engines);
        return StreamingDiagnostics.MapGpuProcesses(counters, processSnapshot?.Invoke() ?? Processes(), gameExecutables);
    }

    public void Dispose() => Stop();

    private void Stop()
    {
        _query?.Dispose();
        _query = null;
    }

    private static List<StreamingProcessInfo> Processes()
    {
        Process[] processes;
        try { processes = Process.GetProcesses(); }
        catch (Exception error) when (Recoverable(error)) { return []; }
        var result = new List<StreamingProcessInfo>(processes.Length);
        try
        {
            foreach (var process in processes)
            {
                try
                {
                    var priority = process.PriorityClass switch
                    {
                        ProcessPriorityClass.Idle => PriorityLevel.Idle,
                        ProcessPriorityClass.BelowNormal => PriorityLevel.BelowNormal,
                        ProcessPriorityClass.AboveNormal => PriorityLevel.AboveNormal,
                        ProcessPriorityClass.High or ProcessPriorityClass.RealTime => PriorityLevel.High,
                        _ => PriorityLevel.Normal
                    };
                    result.Add(new(process.Id, process.ProcessName, priority));
                }
                catch (Exception error) when (Recoverable(error)) { }
            }
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
        return result;
    }

    private static bool Recoverable(Exception error) => error is InvalidOperationException or
        System.ComponentModel.Win32Exception or UnauthorizedAccessException or ArgumentException;
}
