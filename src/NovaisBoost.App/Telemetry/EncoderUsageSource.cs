using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

internal interface IEncoderUsageProvider
{
    bool Start();
    IReadOnlyList<EncoderUsageReading> Read();
    void Stop();
}

/// <summary>Combines exact encoder readers while keeping provider and adapter identity in each sample.</summary>
internal sealed class EncoderUsageSource : ITelemetrySource
{
    public const string PdhCounter = @"\GPU Engine(*)\Utilization Percentage";
    public static readonly TelemetrySourceDescriptor Description = new("encoder-usage", ["ST-01"],
        new(TimeSpan.FromMilliseconds(25), TimeSpan.FromMilliseconds(5)));

    private readonly IEncoderUsageProvider[] _providers;
    private readonly List<IEncoderUsageProvider> _active = [];

    public EncoderUsageSource(IEnumerable<IEncoderUsageProvider>? providers = null) =>
        _providers = (providers ?? [new NvmlEncoderUsageProvider(), new AdlxEncoderUsageProvider(), new PdhEncoderUsageProvider()]).ToArray();

    public TelemetrySourceDescriptor Descriptor => Description;

    public bool Start()
    {
        Stop();
        foreach (var provider in _providers)
            if (provider.Start())
                _active.Add(provider);
        return _active.Count > 0;
    }

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp) =>
        EncoderUsageMetrics.Samples(_active.SelectMany(provider => provider.Read()), timestamp);

    public void Stop()
    {
        foreach (var provider in _active)
            provider.Stop();
        _active.Clear();
    }
}

internal sealed class NvmlEncoderUsageProvider(Func<bool>? available = null,
    Func<IReadOnlyList<EncoderUsageReading>>? read = null) : IEncoderUsageProvider
{
    private readonly Func<bool> _available = available ?? Nvml.HasEncoderUtilization;
    private readonly Func<IReadOnlyList<EncoderUsageReading>> _read = read ?? Nvml.ReadEncoderUtilization;

    public bool Start() => _available();
    public IReadOnlyList<EncoderUsageReading> Read() => _read();
    public void Stop() { }
}

/// <summary>ADLX 2.0 only reports total GPU usage, which is not encoder load; no production fallback is published.</summary>
internal sealed class AdlxEncoderUsageProvider(Func<IReadOnlyList<EncoderUsageReading>>? read = null) : IEncoderUsageProvider
{
    private readonly Func<IReadOnlyList<EncoderUsageReading>>? _read = read;

    public bool Start() => _read is not null;
    public IReadOnlyList<EncoderUsageReading> Read() => _read?.Invoke() ?? [];
    public void Stop() { }
}

internal sealed class PdhEncoderUsageProvider(IPdhApi? api = null) : IEncoderUsageProvider
{
    private PdhCounterQuery? _query;

    public bool Start()
    {
        Stop();
        _query = PdhCounterQuery.Open([EncoderUsageSource.PdhCounter], api);
        return _query is not null;
    }

    public IReadOnlyList<EncoderUsageReading> Read() => _query?.Collect() == true
        ? EncoderUsageMetrics.FromPdh(_query.ReadArray(EncoderUsageSource.PdhCounter)) : [];

    public void Stop()
    {
        _query?.Dispose();
        _query = null;
    }
}
