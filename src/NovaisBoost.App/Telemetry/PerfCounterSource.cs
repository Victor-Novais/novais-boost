using System.Runtime.InteropServices;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

internal interface IPdhApi
{
    bool Open(out nint query);
    bool Add(nint query, string path, out nint counter);
    bool Collect(nint query);
    double? Read(nint counter);
    void Close(nint query);

    /// <summary>Every instance of a wildcard counter such as "\Processor Information(*)\% Processor Utility".</summary>
    IReadOnlyList<(string Instance, double Value)>? ReadArray(nint counter) => null;
}

internal sealed class PdhCounterQuery : IDisposable
{
    private readonly IPdhApi _api;
    private readonly Dictionary<string, nint> _counters = new(StringComparer.Ordinal);
    private nint _query;

    private PdhCounterQuery(IPdhApi api, nint query)
    {
        _api = api;
        _query = query;
    }

    public static PdhCounterQuery? Open(IEnumerable<string> paths, IPdhApi? api = null)
    {
        api ??= WindowsPdhApi.Instance;
        if (!api.Open(out var handle))
            return null;

        var query = new PdhCounterQuery(api, handle);
        try
        {
            foreach (var path in paths.Distinct(StringComparer.Ordinal))
                if (api.Add(handle, path, out var counter))
                    query._counters.Add(path, counter);
            if (query._counters.Count > 0 && query.Collect())
                return query;
        }
        catch
        {
            query.Dispose();
            throw;
        }
        query.Dispose();
        return null;
    }

    public bool Collect() => _query != 0 && _api.Collect(_query);

    public double? Read(string path) => _query != 0 && _counters.TryGetValue(path, out var counter) &&
        _api.Read(counter) is double value && double.IsFinite(value) ? value : null;

    /// <summary>Instances with a finite value; empty when the counter was not added or not collected.</summary>
    public IReadOnlyList<(string Instance, double Value)> ReadArray(string path) =>
        _query != 0 && _counters.TryGetValue(path, out var counter) && _api.ReadArray(counter) is { } values
            ? values.Where(item => double.IsFinite(item.Value)).ToArray() : [];

    public void Dispose()
    {
        var handle = Interlocked.Exchange(ref _query, 0);
        if (handle != 0)
            _api.Close(handle);
    }
}

internal sealed class PerfCounterSource(IPdhApi? api = null) : ITelemetrySource
{
    internal const string DpcTime = @"\Processor Information(_Total)\% DPC Time";
    internal const string InterruptTime = @"\Processor Information(_Total)\% Interrupt Time";
    internal const string DpcRate = @"\Processor Information(_Total)\DPCs Queued/sec";
    internal const string InterruptRate = @"\Processor Information(_Total)\Interrupts/sec";
    internal const string Performance = @"\Processor Information(_Total)\% Processor Performance";
    internal const string PerformanceLimit = @"\Processor Information(_Total)\% Performance Limit";
    internal const string MaximumFrequency = @"\Processor Information(_Total)\% of Maximum Frequency";

    private static readonly (string Id, string Path)[] Counters =
    [
        ("CP-01", @"\Processor Information(_Total)\% Processor Utility"),
        ("CP-15", @"\System\Context Switches/sec"),
        ("CP-16", InterruptRate),
        ("RM-17", @"\Memory\Page Faults/sec"),
        ("RM-18", @"\Memory\Pages Input/sec"),
        ("RM-20", @"\Memory\Pages/sec")
    ];

    public static readonly TelemetrySourceDescriptor Description = new("pdh", Array.AsReadOnly(Counters.Select(counter => counter.Id).ToArray()),
        new(TimeSpan.FromMilliseconds(12), TimeSpan.FromMilliseconds(2)));
    private PdhCounterQuery? _query;

    public TelemetrySourceDescriptor Descriptor => Description;

    public bool Start()
    {
        _query ??= PdhCounterQuery.Open(Counters.Select(counter => counter.Path), api);
        return _query is not null;
    }

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        var collected = _query?.Collect() == true;
        foreach (var (id, path) in Counters)
        {
            var value = collected ? _query!.Read(path) : null;
            yield return new(id, timestamp, value, "PDH " + path,
                value.HasValue ? MetricQuality.Measured : MetricQuality.Unavailable);
        }
    }

    public void Stop()
    {
        _query?.Dispose();
        _query = null;
    }
}

internal sealed partial class WindowsPdhApi : IPdhApi
{
    public static readonly WindowsPdhApi Instance = new();
    private WindowsPdhApi() { }

    public bool Open(out nint query) => PdhOpenQuery(null, 0, out query) == 0;
    public bool Add(nint query, string path, out nint counter) => PdhAddEnglishCounter(query, path, 0, out counter) == 0;
    public bool Collect(nint query) => PdhCollectQueryData(query) == 0;
    public double? Read(nint counter) => PdhGetFormattedCounterValue(counter, 0x200 | 0x8000, 0, out var value) == 0 &&
        value.Status <= 1 ? value.Value : null; // PDH_FMT_DOUBLE | PDH_FMT_NOCAP100; VALID_DATA or NEW_DATA.
    public void Close(nint query) => _ = PdhCloseQuery(query);

    public IReadOnlyList<(string Instance, double Value)>? ReadArray(nint counter)
    {
        uint size = 0;
        const uint MoreData = 0x800007D2; // PDH_MORE_DATA
        if (PdhGetFormattedCounterArrayW(counter, 0x200 | 0x8000, ref size, out _, IntPtr.Zero) != MoreData || size == 0)
            return null;
        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            if (PdhGetFormattedCounterArrayW(counter, 0x200 | 0x8000, ref size, out var count, buffer) != 0)
                return null;
            var items = new List<(string, double)>((int)count);
            var stride = Marshal.SizeOf<FormattedItem>();
            for (var index = 0; index < count; index++)
            {
                var item = Marshal.PtrToStructure<FormattedItem>(buffer + index * stride);
                if (item.Value.Status <= 1 && Marshal.PtrToStringUni(item.Name) is { } name)
                    items.Add((name, item.Value.Value));
            }
            return items;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FormattedItem
    {
        public IntPtr Name;
        public FormattedCounter Value;
    }

    [LibraryImport("pdh.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint PdhGetFormattedCounterArrayW(nint counter, uint format, ref uint size, out uint count, IntPtr items);

    [StructLayout(LayoutKind.Sequential)]
    private struct FormattedCounter
    {
        public uint Status;
        public double Value;
    }

    [LibraryImport("pdh.dll", EntryPoint = "PdhOpenQueryW", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint PdhOpenQuery(string? source, nuint userData, out nint query);

    [LibraryImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint PdhAddEnglishCounter(nint query, string path, nuint userData, out nint counter);

    [LibraryImport("pdh.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint PdhCollectQueryData(nint query);

    [LibraryImport("pdh.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint PdhGetFormattedCounterValue(nint counter, uint format, nint type, out FormattedCounter value);

    [LibraryImport("pdh.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint PdhCloseQuery(nint query);
}
