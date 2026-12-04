using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using NovaisBoost.Core;

namespace NovaisBoost.Benchmarks;

internal static class Program
{
    private static void Main() => BenchmarkRunner.Run<CoreBenchmarks>();
}

[MemoryDiagnoser]
public sealed class CoreBenchmarks
{
    private readonly double[] _frames = Enumerable.Range(0, 10_000).Select(index => index % 97 == 0 ? 24d : 6d).ToArray();
    private readonly FrameStats[] _before;
    private readonly FrameStats[] _after;
    private readonly Random _random = new(7);

    public CoreBenchmarks()
    {
        _before = Enumerable.Range(0, BenchmarkSession.MinRounds).Select(_ => FrameAnalysis.Compute(_frames)).ToArray();
        _after = Enumerable.Range(0, BenchmarkSession.MinRounds).Select(_ => FrameAnalysis.Compute(_frames.Select(value => value * 0.98).ToArray())).ToArray();
    }

    [Benchmark]
    public FrameStats FrameAnalysis10k() => FrameAnalysis.Compute(_frames);

    [Benchmark]
    public SessionResult BenchmarkSessionBootstrap10k() => BenchmarkSession.Evaluate(_before, _after, _random.Next());
}
