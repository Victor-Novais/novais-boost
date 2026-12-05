using System.Diagnostics;
using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Read-only, bounded polling of process CPU time and I/O counters during a benchmark capture.</summary>
internal static class ProcessActivitySampler
{
    private const int MaximumProcessesPerTick = 1000;
    private const int MaximumSamples = 100_000;
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(250);

    public static IReadOnlyList<ProcessActivitySample> Measure(TimeSpan duration, string excludedProcessName, CancellationToken cancel)
    {
        var samples = new List<ProcessActivitySample>();
        var previous = new Dictionary<int, (TimeSpan Cpu, ulong? Io, double Offset, string Name)>();
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < duration && !cancel.IsCancellationRequested && samples.Count < MaximumSamples)
        {
            var tick = watch.Elapsed.TotalSeconds;
            Process[] processes;
            try
            {
                var all = Process.GetProcesses();
                processes = all.Take(MaximumProcessesPerTick).ToArray();
                foreach (var skipped in all.Skip(MaximumProcessesPerTick))
                    skipped.Dispose();
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                cancel.WaitHandle.WaitOne(Interval);
                continue;
            }

            try
            {
                foreach (var process in processes)
                {
                    try
                    {
                        var name = process.ProcessName;
                        if (string.Equals(name, Path.GetFileNameWithoutExtension(excludedProcessName), StringComparison.OrdinalIgnoreCase) ||
                            !TryRead(process, out var cpu, out var io))
                            continue;

                        if (previous.TryGetValue(process.Id, out var before))
                        {
                            var seconds = tick - before.Offset;
                            var cpuSeconds = (cpu - before.Cpu).TotalSeconds;
                            var ioPerSecond = io is { } currentIo && before.Io is { } previousIo && currentIo >= previousIo
                                ? (currentIo - previousIo) / seconds : (double?)null;
                            if (seconds > 0 && cpuSeconds >= 0)
                            {
                                var cpuPercent = Math.Clamp(cpuSeconds / seconds / Math.Max(Environment.ProcessorCount, 1) * 100, 0, 100);
                                if (cpuPercent >= 0.25 || ioPerSecond >= 32 * 1024)
                                    samples.Add(new ProcessActivitySample(tick, name, cpuPercent, ioPerSecond));
                            }
                        }
                        previous[process.Id] = (cpu, io, tick, name);
                    }
                    catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
                    {
                        // Process exit and access denial are normal during a live process snapshot.
                    }
                }
            }
            finally
            {
                foreach (var process in processes)
                    process.Dispose();
            }

            var remaining = duration - watch.Elapsed;
            if (remaining > TimeSpan.Zero)
                cancel.WaitHandle.WaitOne(remaining < Interval ? remaining : Interval);
        }
        return samples;
    }

    private static bool TryRead(Process process, out TimeSpan cpu, out ulong? io)
    {
        cpu = process.TotalProcessorTime;
        io = null;
        IntPtr handle;
        try { handle = process.Handle; }
        catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return true;
        }
        if (!GetProcessIoCounters(handle, out var counters))
            return true;
        io = counters.ReadTransferCount + counters.WriteTransferCount;
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessIoCounters(IntPtr process, out IoCounters counters);
}
