using System.Buffers.Binary;
using System.Text;
using NovaisBoost.App;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class WifiProbeTests : IDisposable
{
    private readonly string _language = Strings.Language;

    public WifiProbeTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    internal static byte[] Connection(string ssid, uint phy, uint quality)
    {
        var buffer = new byte[520 + 68];
        var association = buffer.AsSpan(520);
        BinaryPrimitives.WriteUInt32LittleEndian(association, (uint)Encoding.UTF8.GetByteCount(ssid));
        Encoding.UTF8.GetBytes(ssid, association.Slice(4, 32));
        new byte[] { 0xAA, 0xBB, 0xCC, 0x00, 0x11, 0x22 }.CopyTo(association[40..]);
        BinaryPrimitives.WriteUInt32LittleEndian(association[48..], phy);
        BinaryPrimitives.WriteUInt32LittleEndian(association[56..], quality);
        BinaryPrimitives.WriteUInt32LittleEndian(association[60..], 573_500);
        return buffer;
    }

    internal static byte[] Bss(params (string Ssid, byte Octet, int Rssi, uint Khz)[] entries)
    {
        var buffer = new byte[8 + entries.Length * 360];
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, (uint)buffer.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(4), (uint)entries.Length);
        for (var index = 0; index < entries.Length; index++)
        {
            var entry = buffer.AsSpan(8 + index * 360, 360);
            var (ssid, octet, rssi, khz) = entries[index];
            BinaryPrimitives.WriteUInt32LittleEndian(entry, (uint)Encoding.UTF8.GetByteCount(ssid));
            Encoding.UTF8.GetBytes(ssid, entry.Slice(4, 32));
            new byte[] { 0xAA, 0xBB, 0xCC, 0x00, 0x11, octet }.CopyTo(entry[40..]);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[52..], 7);
            BinaryPrimitives.WriteInt32LittleEndian(entry[56..], rssi);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[92..], khz);
        }
        return buffer;
    }

    internal sealed class FakeReader(IReadOnlyList<Guid> adapters, byte[]? connection, byte[]? bss, int? rssi = -80, int? channel = 6) : IWifiReader
    {
        public IReadOnlyList<Guid> ConnectedAdapters() => adapters;
        public byte[]? CurrentConnection(Guid adapter) => connection;
        public int? Rssi(Guid adapter) => rssi;
        public int? Channel(Guid adapter) => channel;
        public byte[]? BssList(Guid adapter) => bss;
    }

    private static FakeReader Weak() => new([Guid.NewGuid()], Connection("Casa", 8, 40),
        Bss(("Casa", 0x22, -80, 2_437_000), ("Casa", 0x23, -50, 5_180_000), ("A", 1, -70, 2_437_000), ("B", 2, -70, 2_442_000), ("C", 3, -70, 2_432_000)));

    [Fact]
    public void ProbeReadsTheFirstConnectedAdapterWithItsNeighbours()
    {
        var report = WifiProbe.Read(Weak())!;
        Assert.Equal("Casa", report.Connection.Ssid);
        Assert.Equal(-80, report.Connection.RssiDbm);
        Assert.Equal((WifiBand.Ghz24, 6), (report.Connection.Band, report.Connection.Channel));
        Assert.Equal(5, report.Networks.Count);
        Assert.Equal("Wi-Fi 5 · 2,4 GHz · canal 6 · -80 dBm", WifiAnalysis.Summary(report.Connection));
    }

    [Fact]
    public void ProbeIsNullWithoutAdapterOrWithAnUnreadableConnection()
    {
        Assert.Null(WifiProbe.Read(new FakeReader([], Connection("x", 8, 50), null)));
        Assert.Null(WifiProbe.Read(new FakeReader([Guid.NewGuid()], null, null)));
        Assert.Null(WifiProbe.Read(new FakeReader([Guid.NewGuid()], new byte[10], null)));
        Assert.Empty(WifiProbe.Read(new FakeReader([Guid.NewGuid()], Connection("x", 8, 50), null))!.Networks);
        var skipped = new FakeReader([Guid.NewGuid(), Guid.NewGuid()], Connection("x", 8, 50), null);
        Assert.NotNull(WifiProbe.Read(skipped));
    }

    [Fact]
    public void SourcePublishesNw09AndStaysInactiveWithoutWifi()
    {
        var source = new WifiSource(Weak());
        Assert.Equal(MetricCollectors.Published["wifi"], source.Descriptor.MetricIds);
        Assert.True(source.Start());
        var sample = Assert.Single(source.Sample(DateTimeOffset.UnixEpoch));
        Assert.Equal("NW-09", sample.MetricId);
        Assert.Equal("Wi-Fi 5 · 2,4 GHz · canal 6 · -80 dBm", sample.Text);
        Assert.Equal("wifi", MetricCatalog.LoadEmbedded().Find("NW-09")!.Collector);

        var none = new WifiSource(new FakeReader([], null, null));
        Assert.False(none.Start());
        Assert.Equal(MetricQuality.Unavailable, Assert.Single(none.Sample(DateTimeOffset.UnixEpoch)).Quality);
        none.Stop();
    }

    [Fact]
    public void NetworkScreenShowsTheWifiLinkAndItsRecommendations()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([], network: new NetworkAndWifiTests.ReplayNetwork(), configure: runtime => runtime with { WifiReader = Weak() });
        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "9\n1\n9\n3\n0\n");
        Assert.Contains("Casa", output);
        Assert.Contains("canal 6", output);
        Assert.Contains(Strings.T("wifi.weakTitle", -80), output);
        Assert.Contains(Strings.T("wifi.bandTitle", "5 GHz", -50), output);
        Assert.Contains(app.Measurements.Report(), report => report.MetricId == "NW-09" && report.Latest?.Text is { Length: > 0 });
    }
}
