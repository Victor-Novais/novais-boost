using System.Diagnostics;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class StreamingGpuProcessReaderTests
{
    [WindowsFact]
    public void ReaderUsesPdhPidAndReadOnlyWindowsProcessPriority()
    {
        using var process = Process.GetCurrentProcess();
        var api = new PdhFixture((process.Id, 42d));
        using var reader = new StreamingGpuProcessReader([process.ProcessName], api);

        Assert.True(reader.Start());
        var reading = Assert.Single(reader.Read());

        Assert.Equal(process.Id, reading.ProcessId);
        Assert.Equal("0x0_0x1", reading.Adapter);
        Assert.Equal(42, reading.UtilizationPercent);
        Assert.Contains(reading.Priority, Enum.GetValues<PriorityLevel>());
        Assert.Equal(2, api.CollectionCalls);
        reader.Dispose();
        Assert.Equal(1, api.CloseCalls);
    }

    [Fact]
    public void ReaderUsesInjectedProcessSnapshotAndReturnsEmptyWhenPdhCannotCollect()
    {
        var api = new PdhFixture((11, 25d)) { CollectionResults = [true, false] };
        using var reader = new StreamingGpuProcessReader(["game.exe"], api,
            () => [new(11, "game", PriorityLevel.Normal)]);

        Assert.True(reader.Start());
        Assert.Empty(reader.Read());
        Assert.Equal(2, api.CollectionCalls);
    }

    [Fact]
    public void ReaderStaysUnavailableWhenPdhCannotOpen()
    {
        var api = new PdhFixture((11, 25d)) { CanOpen = false };
        using var reader = new StreamingGpuProcessReader(["game.exe"], api,
            () => [new(11, "game", PriorityLevel.Normal)]);

        Assert.False(reader.Start());
        Assert.Empty(reader.Read());
        Assert.Equal(0, api.CloseCalls);
    }

    private sealed class PdhFixture((int ProcessId, double Value) reading) : IPdhApi
    {
        private bool _collected;
        public bool CanOpen { get; init; } = true;
        public IReadOnlyList<bool> CollectionResults { get; init; } = [true, true];
        public int CollectionCalls { get; private set; }
        public int CloseCalls { get; private set; }

        public bool Open(out nint query)
        {
            query = 1;
            return CanOpen;
        }

        public bool Add(nint query, string path, out nint counter)
        {
            Assert.Equal(1, query);
            Assert.Equal(StreamingGpuProcessReader.Engines, path);
            counter = 2;
            return true;
        }

        public bool Collect(nint query)
        {
            Assert.Equal(1, query);
            var index = CollectionCalls++;
            _collected = index < CollectionResults.Count && CollectionResults[index];
            return _collected;
        }

        public double? Read(nint counter) => null;
        public void Close(nint query) => CloseCalls++;

        public IReadOnlyList<(string Instance, double Value)>? ReadArray(nint counter) => _collected
            ? [($"pid_{reading.ProcessId}_luid_0x0_0x1_phys_0_eng_0_engtype_3D", reading.Value)]
            : [];
    }
}
