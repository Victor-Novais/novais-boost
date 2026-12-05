using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class NetworkAndWifiTests
{
    [Fact]
    public void RecordedDnsResultsRankFailuresBeforeLatencyAndDoNotDuplicateTheCurrentResolver()
    {
        var probe = new ReplayNetwork();
        var results = probe.BenchmarkDns(probe.FindAdapter() with { DnsAddresses = ["1.1.1.1"] });

        Assert.Equal("Atual", results[0].Name);
        Assert.Equal(5, results[0].MedianMs);
        Assert.Equal(1, Assert.Single(results, item => item.Server == "8.8.8.8").Failures);
        var failed = results[^1];
        Assert.Equal(8, failed.Failures);
        Assert.Equal(double.PositiveInfinity, failed.MedianMs);
        Assert.Single(results, item => item.Server == "1.1.1.1");
    }

    [Fact]
    public void PingCountsTimeoutsAndTransportErrorsAndHonorsCancellationBetweenSamples()
    {
        using var cancel = new CancellationTokenSource();
        var samples = File.ReadAllLines(Fixture("ping-samples.txt"));
        var index = 0;
        var stats = NetworkTools.SamplePing(samples.Length, () => samples[index++] switch
        {
            "transport-error" => throw new PingException("captured adapter error"),
            "timeout" => null,
            var milliseconds => double.Parse(milliseconds, CultureInfo.InvariantCulture)
        }, () =>
        {
            if (index == 4)
                cancel.Cancel();
        }, cancel.Token);

        Assert.Equal(4, stats.Sent);
        Assert.Equal(2, stats.Received);
        Assert.Equal(50, stats.LossPercent);
        Assert.Equal(10.5, stats.AverageMs);
    }

    [Theory]
    [InlineData("S", true)]
    [InlineData("N", false)]
    public void DnsMenuRequiresConsentBeforeTheAdapterReceivesCommands(string answer, bool apply)
    {
        using var fixture = new MenuFixture();
        var system = new DnsSystem();
        var network = new ReplayNetwork();
        var app = fixture.Create([], network: network, dns: new WindowsDnsSettings(system));

        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, $"9\n2\nA\n{answer}\n0\n");

        Assert.Contains("Cloudflare", output);
        Assert.Contains("1.1.1.1", output);
        if (apply)
        {
            Assert.Equal([
                "netsh.exe interface ipv4 set dnsservers name=12 source=static address=1.1.1.1 register=primary validate=no",
                "netsh.exe interface ipv4 add dnsservers name=12 address=1.0.0.1 index=2 validate=no",
                "ipconfig.exe /flushdns"
            ], system.Commands);
            Assert.NotNull(app.Snapshots.GetActive());
        }
        else
        {
            Assert.Empty(system.Commands);
            Assert.Null(app.Snapshots.GetActive());
            Assert.Empty(fixture.Events);
        }
    }

    [Fact]
    public void PingMenuUsesRecordedResultsAndExplainsWifiAndBufferbloat()
    {
        using var fixture = new MenuFixture();
        var probe = new ReplayNetwork();
        var app = fixture.Create([], network: probe);
        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "9\n1\n9\n3\n0\n");

        Assert.Contains("Roteador (192.0.2.1)", output);
        Assert.Contains("Bufferbloat", output);
        Assert.Contains("25 Mbps", output);
        LocalizedAssert.Contains("Você está no Wi-Fi", "You're on Wi-Fi", output);
        LocalizedAssert.Contains("placa de rede já está ajustada", "network card is already set", output);
        Assert.Equal(["192.0.2.1", "recorded-under-load", "recorded-upload"], probe.Requests);
        Assert.Contains(Strings.T("bufferbloat.underUpload"), output);
        Assert.Contains(Strings.T("bufferbloat.directions", "B", 47d, "C", 147d, 8d), output);
        Assert.Contains("Bufferbloat: C", output);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void GameServerMenuRanksTheRelayFixtureSelectedThroughSpectre()
    {
        using var fixture = new MenuFixture();
        var probe = new ReplayNetwork();
        var app = fixture.Create([], network: probe);
        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "9\n4\n0\n", keys: [ConsoleKey.Enter]);

        Assert.Contains("Sao Paulo (gru)", output);
        Assert.Contains("Miami (mia)", output);
        Assert.Contains(fixture.Messages, line => line.Contains("Ping de servidores (cs2)", StringComparison.Ordinal));
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void WeeklyNetworkChangesDnsOnlyAfterTheUserHasAppliedTheDnsTweak()
    {
        using var fixture = new MenuFixture();
        var probe = new ReplayNetwork();
        var maintenance = new MaintenanceDouble();
        var dns = new DnsSystem();
        var app = fixture.Create([], network: probe, dns: new WindowsDnsSettings(dns), maintenance: maintenance);
        Assert.Equal(0, MaintenanceTasks.Run("rede", app));
        Assert.Empty(dns.Commands);
        Assert.Equal("1.1.1.1", Assert.Single(probe.Requests));

        var adapter = probe.FindAdapter();
        var applied = NetworkTools.DnsTweak(Guid.Parse(adapter.Id), adapter.Name, ("Teste anterior", "192.0.2.54", "192.0.2.55"));
        app.Engine.Apply(applied, dryRun: false);
        dns.Commands.Clear();
        Assert.Equal(0, MaintenanceTasks.Run("rede", app));

        Assert.Contains(dns.Commands, command => command.Contains("address=1.1.1.1", StringComparison.Ordinal));
        Assert.Contains("Cloudflare", Assert.Single(maintenance.Notifications));
        Assert.Equal(2, Assert.IsType<SnapshotInfo>(app.Snapshots.GetActive()).TweakCount);
    }

    [Fact]
    public void DnsAdapterParsesStaticAddressesRestoresAutomaticAndRejectsAnAbsentAdapter()
    {
        var system = new DnsSystem { NameServers = "192.0.2.53 , 192.0.2.54  " };
        var settings = new WindowsDnsSettings(system);
        var action = new DnsAction(Guid.NewGuid(), "Adaptador [teste]", ["1.1.1.1"]);
        Assert.Equal(["192.0.2.53", "192.0.2.54"], settings.Read(action).Servers);
        system.NameServers = null;
        Assert.Empty(settings.Read(action).Servers);

        settings.Write(action, new DnsState([]));
        Assert.Equal(["netsh.exe interface ipv4 set dnsservers name=12 source=dhcp", "ipconfig.exe /flushdns"], system.Commands);
        system.HasAdapter = false;
        Assert.Contains(action.Alias, Assert.Throws<InvalidOperationException>(() => settings.Write(action, new DnsState([]))).Message);
        Assert.Equal(2, system.Commands.Count);
    }

    [Fact]
    public void WifiOnlyResumesConnectedAdaptersThatWereSuccessfullyPaused()
    {
        using var log = new MenuFixture();
        var list = File.ReadAllBytes(Fixture("wlan-interface-list.bin"));
        var ids = WifiScan.ParseConnected(list);
        Assert.Equal([
            new Guid("caaf8adc-4e88-4cd3-bc19-b3f6e22b3ba9"),
            new Guid("ea4a6360-f7bc-40a9-b341-b2ad802788f5")
        ], ids);
        var driver = new WifiDriver(list) { Refused = ids[1] };
        var wifi = new WifiScan(driver);
        wifi.Resume(log);
        Assert.Equal(0, driver.Opens);
        Assert.Equal(1, wifi.Pause(log));
        wifi.Resume(log);
        Assert.Equal([(ids[0], false), (ids[1], false), (ids[0], true)], driver.Changes);
        Assert.Equal(3, driver.Closes);
        Assert.Contains(log.Messages, message => message.Contains("erro 5", StringComparison.Ordinal));
        Assert.Contains(log.Messages, message => message.Contains("religada", StringComparison.Ordinal));
        Assert.Empty(WifiScan.ParseConnected(list.AsSpan(0, list.Length - 1)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WifiUnavailableOrNoOutputDoesNotRecordAnyChange(bool opens)
    {
        using var log = new MenuFixture();
        var driver = new WifiDriver(null) { Available = opens };
        var scan = new WifiScan(driver);

        Assert.Equal(0, scan.Pause(log));
        scan.Resume(log);
        Assert.Empty(driver.Changes);
        Assert.Equal(opens ? 1 : 0, driver.Closes);
    }

    private static string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    internal sealed class ReplayNetwork : INetworkDiagnostics
    {
        public List<string> Requests { get; } = [];
        public NetworkProbeAdapter FindAdapter() => new("b83d70f8-b8a6-417d-a6a5-949322be4feb",
            "Adaptador [teste]", true, IPAddress.Parse("192.0.2.1"), ["192.0.2.53"]);
        public IReadOnlyList<DnsResult> BenchmarkDns(NetworkProbeAdapter? adapter)
        {
            var samples = File.ReadLines(Fixture("dns-timings.csv")).Select(line => line.Split(',')).ToDictionary(
                columns => columns[0], columns => new Queue<string>(columns.Skip(1)), StringComparer.Ordinal);
            return NetworkTools.BenchmarkDns(adapter?.DnsAddresses ?? [], (server, _) =>
                double.TryParse(samples[server].Dequeue(), NumberStyles.Float, CultureInfo.InvariantCulture, out var elapsed) ? elapsed : null);
        }
        public PingStats Ping(string host, int count, int intervalMs)
        {
            Requests.Add(host);
            return NetworkAnalysis.Ping([9, null, 12]);
        }
        public (PingStats Loaded, double UploadMbps)? BufferbloatUpload(PingStats idle)
        {
            Requests.Add("recorded-upload");
            return (NetworkAnalysis.Ping([150, 160, 170]), 8);
        }
        public (PingStats Idle, PingStats Loaded, double DownloadMbps) Bufferbloat()
        {
            Requests.Add("recorded-under-load");
            return (NetworkAnalysis.Ping([12, 13, 14]), NetworkAnalysis.Ping([55, 60, 65]), 25);
        }
        public IReadOnlyList<(string Name, PingStats Stats)> ValveRelays(int appId) =>
            GameNetwork.RankRelays(File.ReadAllText(Fixture("valve-relays.json")), address => NetworkAnalysis.Ping(address == "192.0.2.15" ? [10] : [30]));
        public PingStats Tcp(string host, int port) => NetworkAnalysis.Ping([]);
    }

    private sealed class DnsSystem : IWindowsDnsSystem
    {
        public List<string> Commands { get; } = [];
        public string? NameServers { get; set; } = "192.0.2.53";
        public bool HasAdapter { get; set; } = true;
        public string? ReadNameServers(Guid adapter) => NameServers;
        public int? GetIndex(Guid adapter) => HasAdapter ? 12 : null;
        public void Run(string program, params string[] arguments)
        {
            Commands.Add(program + " " + string.Join(' ', arguments));
            var address = arguments.FirstOrDefault(argument => argument.StartsWith("address=", StringComparison.Ordinal));
            if (address is not null)
                NameServers = arguments.Contains("add") ? NameServers + " " + address[8..] : address[8..];
        }
    }

    private sealed class WifiDriver(byte[]? list) : IWifiDriver
    {
        public bool Available { get; init; } = true;
        public Guid Refused { get; init; }
        public int Opens { get; private set; }
        public int Closes { get; private set; }
        public List<(Guid Adapter, bool Enabled)> Changes { get; } = [];
        public bool TryOpen(out IntPtr handle)
        {
            Opens++;
            handle = 1;
            return Available;
        }
        public byte[]? ReadInterfaces(IntPtr handle) => list;
        public int SetBackgroundScan(IntPtr handle, Guid adapter, bool enabled)
        {
            Changes.Add((adapter, enabled));
            return adapter == Refused ? 5 : 0;
        }
        public void Close(IntPtr handle) => Closes++;
    }
}
