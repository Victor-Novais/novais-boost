using NovaisBoost.App.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class ThreadCpuTests
{
    [Fact]
    public void ThreadCountersUseOnlyConsecutiveSamplesFromTheSameProcess()
    {
        var clock = new Clock();
        var process = Snapshot((1, 100), (2, 200), (3, 500));
        var requests = new List<int?>();
        var reader = new ForegroundThreadCpuReader(id => { requests.Add(id); return process; }, clock);
        Assert.Empty(reader.Read());
        Assert.True(reader.Start());
        Assert.Empty(reader.Read());

        clock.Milliseconds = 1_000;
        process = Snapshot((1, 350), (3, 100), (4, 50));
        Assert.Equal(new ThreadCpuReading("fixture", 1, 25), Assert.Single(reader.Read()));

        clock.Milliseconds = 2_000;
        process = Snapshot((2, 900), (4, 150));
        Assert.Equal(new ThreadCpuReading("fixture", 4, 10), Assert.Single(reader.Read()));
        Assert.Equal([null, 77, 77], requests);
    }

    [Fact]
    public void MissingForegroundAndReusedProcessIdsDoNotPublishReadings()
    {
        var clock = new Clock();
        ProcessThreadTimes? process = null;
        var reader = new ForegroundThreadCpuReader(_ => process, clock);
        Assert.False(reader.Start());
        Assert.Empty(reader.Read());

        process = Snapshot((1, 100));
        Assert.True(reader.Start());
        process = null;
        clock.Milliseconds = 250;
        Assert.Empty(reader.Read());
        clock.Milliseconds = 500;
        var replacement = Snapshot((1, 1000));
        process = replacement with { StartedAt = replacement.StartedAt.AddSeconds(1) };
        Assert.Empty(reader.Read());
        reader.Stop();
        Assert.Empty(reader.Read());
    }

    [Fact]
    public void SourceKeepsTheEightHighestValidCpuReadings()
    {
        var reader = new Reader();
        var source = new GameThreadSource(reader);
        Assert.True(source.Start());
        var timestamp = DateTimeOffset.UnixEpoch;
        var samples = source.Sample(timestamp).ToArray();
        Assert.Equal(Enumerable.Range(4, 8).Reverse().Select(value => (double?)value), samples.Select(sample => sample.Value));
        Assert.All(samples, sample => Assert.Equal(("CP-03", timestamp), (sample.MetricId, sample.Timestamp)));
        Assert.Equal("fixture/11", samples[0].Dimension);
        source.Stop();
        Assert.True(reader.Stopped);
    }

    private static ProcessThreadTimes Snapshot(params (int Id, int Milliseconds)[] threads) =>
        new(77, "fixture", DateTime.UnixEpoch, threads.ToDictionary(thread => thread.Id, thread => TimeSpan.FromMilliseconds(thread.Milliseconds)));

    private sealed class Clock : TimeProvider
    {
        public int Milliseconds { get; set; }
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Milliseconds;
    }

    private sealed class Reader : IThreadCpuReader
    {
        public bool Stopped { get; private set; }
        public bool Start() => true;
        public void Stop() => Stopped = true;
        public IReadOnlyList<ThreadCpuReading> Read() => [.. Enumerable.Range(1, 11).Select(index => new ThreadCpuReading("fixture", index, index)),
            new("fixture", 12, double.NaN), new("fixture", 13, -1)];
    }
}
