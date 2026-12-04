using System.Net;
using NovaisBoost.App;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class TracerouteRunnerTests : IDisposable
{
    private readonly string _language = Strings.Language;

    public TracerouteRunnerTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    private sealed class ScriptedProbe(Func<int, int, TraceProbeResult> reply) : ITraceProbe
    {
        public List<(int Ttl, int Attempt)> Calls { get; } = [];

        public TraceProbeResult Send(IPAddress target, int ttl, int timeoutMs)
        {
            var attempt = Calls.Count(call => call.Ttl == ttl);
            Calls.Add((ttl, attempt));
            return reply(ttl, attempt);
        }
    }

    private static TraceProbeResult Router(string address, double ms) => new(true, false, IPAddress.Parse(address), ms);

    private static readonly IPAddress Target = IPAddress.Parse("203.0.113.9");

    private static IPAddress? Resolve(string host) => host == "falha" ? null : Target;

    [Fact]
    public void TraceStopsAtTheTargetAndAveragesTheProbesOfEachHop()
    {
        var probe = new ScriptedProbe((ttl, attempt) => ttl switch
        {
            1 => Router("192.168.0.1", 1 + attempt),
            2 => attempt == 1 ? default : Router("177.1.1.1", 10),
            3 => new TraceProbeResult(true, true, Target, 20),
            _ => throw new InvalidOperationException("passou do destino")
        });
        var report = TracerouteRunner.Run("jogo.exemplo", probe, Resolve, probes: 3);
        Assert.True(report.Reached);
        Assert.Equal(3, report.Hops.Count);
        Assert.Equal(2, report.Hops[0].AverageMs);
        Assert.Equal((3, 2), (report.Hops[1].Sent, report.Hops[1].Received));
        Assert.Equal("203.0.113.9", report.Hops[2].Address);
        Assert.Equal(9, probe.Calls.Count);
    }

    [Fact]
    public void ASilentRouteStopsAfterFiveSilentHopsAndDropsTheTrailingSilence()
    {
        var probe = new ScriptedProbe((ttl, _) => ttl == 1 ? Router("192.168.0.1", 2) : default);
        var report = TracerouteRunner.Run("filtrado.exemplo", probe, Resolve, probes: 2);
        Assert.False(report.Reached);
        Assert.Equal(["192.168.0.1"], report.Hops.Select(hop => hop.Address));
        Assert.Equal(6 * 2, probe.Calls.Count);
    }

    [Fact]
    public void MostFrequentAnswerBecomesTheHopAddressAndCancellationStopsTheTrace()
    {
        var probe = new ScriptedProbe((ttl, attempt) => Router(attempt == 1 ? "10.0.0.2" : "10.0.0.1", 5));
        using var cancel = new CancellationTokenSource();
        var hops = TracerouteRunner.Run("exemplo", probe, Resolve, maxHops: 1, probes: 3).Hops;
        Assert.Equal("10.0.0.1", Assert.Single(hops).Address);
        cancel.Cancel();
        Assert.Empty(TracerouteRunner.Run("exemplo", probe, Resolve, probes: 3, cancel: cancel.Token).Hops);
    }

    [Fact]
    public void UnresolvedHostRaisesTheLocalizedError()
    {
        var error = Assert.Throws<InvalidOperationException>(() => TracerouteRunner.Run("falha", new ScriptedProbe((_, _) => default), Resolve));
        Assert.Equal(Strings.T("route.unresolved", "falha"), error.Message);
        Assert.Equal(IPAddress.Parse("10.1.2.3"), TracerouteRunner.ResolveIPv4("10.1.2.3"));
        Assert.Null(TracerouteRunner.ResolveIPv4("nome-que-nao-existe.invalid"));
    }

    private sealed class RouteNetwork(TracerouteReport? report, string? relay) : INetworkDiagnostics
    {
        public List<string> Traced { get; } = [];
        public NetworkProbeAdapter? FindAdapter() => null;
        public PingStats Ping(string host, int count, int intervalMs) => NetworkAnalysis.Ping([10]);
        public (PingStats Idle, PingStats Loaded, double DownloadMbps) Bufferbloat() => (NetworkAnalysis.Ping([10]), NetworkAnalysis.Ping([12]), 10);
        public IReadOnlyList<DnsResult> BenchmarkDns(NetworkProbeAdapter? adapter) => [];
        public IReadOnlyList<(string Name, PingStats Stats)> ValveRelays(int appId) => [];
        public PingStats Tcp(string host, int port) => NetworkAnalysis.Ping(host.Contains("sa-east", StringComparison.Ordinal) ? [20, 22] : [90, 95]);
        public string? ClosestValveRelay(int appId) => relay;

        public TracerouteReport? Trace(string host, CancellationToken cancel = default)
        {
            Traced.Add(host);
            return report;
        }
    }

    private static TracerouteReport Lossy() => new("203.0.113.9",
    [
        new(1, "192.168.0.1", 4, 4, 1, 1), new(2, "177.1.1.1", 4, 2, 9, 11), new(3, "203.0.113.9", 4, 3, 30, 32)
    ], true);

    [Fact]
    public void RouteMenuTracesTheClosestRelayOfAValveGameAndTheBestRegionOfOtherGames()
    {
        var catalog = DataCatalog.Servers();
        var valve = catalog.Games.ToList().FindIndex(game => game.ValveSdrAppId is not null);
        var other = catalog.Games.ToList().FindIndex(game => game.ValveSdrAppId is null && game.Regions.Length > 0);
        Assert.True(valve >= 0 && other >= 0);

        string Run(int gameIndex, string? relay, out RouteNetwork network)
        {
            using var fixture = new MenuFixture();
            network = new RouteNetwork(Lossy(), relay);
            var app = fixture.Create([], network: network);
            var keys = Enumerable.Repeat(ConsoleKey.DownArrow, gameIndex).Append(ConsoleKey.Enter).ToArray();
            var screen = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "9\n5\n0\n", keys: keys);
            Assert.Contains(app.Measurements.Report(), report => report.MetricId == "NW-10" && report.Latest?.Text?.Contains("3 saltos", StringComparison.Ordinal) == true);
            return screen;
        }

        var valveScreen = Run(valve, "203.0.113.5", out var valveNetwork);
        Assert.Equal("203.0.113.5", Assert.Single(valveNetwork.Traced));
        Assert.Contains(Strings.T("route.menu"), valveScreen);
        Assert.Contains("persistente", valveScreen);
        Assert.Contains(Strings.T("route.segment.provider"), valveScreen);

        Run(other, null, out var otherNetwork);
        var best = catalog.Regions.First(region => region.Host.Contains("sa-east", StringComparison.Ordinal)).Host;
        Assert.Equal(best, Assert.Single(otherNetwork.Traced));
    }

    [Fact]
    public void RouteMenuExplainsWhenNoServerAnswersOrNothingIsTraced()
    {
        using var fixture = new MenuFixture();
        var silent = new RouteNetwork(null, null);
        var app = fixture.Create([], network: silent);
        var screen = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "9\n5\n0\n", keys: [ConsoleKey.Enter]);
        Assert.Contains(Strings.T("route.noTarget"), screen);
        Assert.Empty(silent.Traced);

        using var second = new MenuFixture();
        var empty = new RouteNetwork(new TracerouteReport("x", [], false), "203.0.113.5");
        var screenTwo = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), second.Create([], network: empty), "9\n5\n0\n", keys: [ConsoleKey.Enter]);
        Assert.Contains(Strings.T("route.noHops"), screenTwo);
    }

    [Fact]
    public void RouteMetricIsUnavailableWithoutHopsAndPublishedByItsCollector()
    {
        Assert.Equal(MetricQuality.Unavailable, ExistingMetrics.Route(null, DateTimeOffset.UnixEpoch).Quality);
        Assert.Equal(MetricQuality.Unavailable, ExistingMetrics.Route(new TracerouteReport("x", [], false), DateTimeOffset.UnixEpoch).Quality);
        var sample = ExistingMetrics.Route(Lossy(), DateTimeOffset.UnixEpoch);
        Assert.Equal("route", MetricCatalog.LoadEmbedded().Find(sample.MetricId)!.Collector);
        Assert.Equal("203.0.113.9", sample.Dimension);
        Assert.Contains("3 saltos", sample.Text);
    }
}
