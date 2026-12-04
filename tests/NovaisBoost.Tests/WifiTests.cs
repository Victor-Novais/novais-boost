using System.Buffers.Binary;
using System.Text;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class WifiTests
{
    // Layouts from wlanapi.h / windot11.h (see the F37.1 note in docs/DECISOES.md).
    internal static byte[] ConnectionBuffer(string ssid, uint phyType, uint quality, uint rxKbps = 866_700, uint txKbps = 780_000)
    {
        var buffer = new byte[520 + 68 + 40];
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, 1);
        var association = buffer.AsSpan(520);
        BinaryPrimitives.WriteUInt32LittleEndian(association, (uint)Encoding.UTF8.GetByteCount(ssid));
        Encoding.UTF8.GetBytes(ssid, association.Slice(4, 32));
        new byte[] { 0xAA, 0xBB, 0xCC, 0x00, 0x11, 0x22 }.CopyTo(association[40..]);
        BinaryPrimitives.WriteUInt32LittleEndian(association[48..], phyType);
        BinaryPrimitives.WriteUInt32LittleEndian(association[56..], quality);
        BinaryPrimitives.WriteUInt32LittleEndian(association[60..], rxKbps);
        BinaryPrimitives.WriteUInt32LittleEndian(association[64..], txKbps);
        return buffer;
    }

    internal static byte[] BssList(params (string Ssid, byte LastOctet, int Rssi, uint Khz, uint Phy)[] entries)
    {
        var buffer = new byte[8 + entries.Length * 360];
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, (uint)buffer.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(4), (uint)entries.Length);
        for (var index = 0; index < entries.Length; index++)
        {
            var entry = buffer.AsSpan(8 + index * 360, 360);
            var (ssid, octet, rssi, khz, phy) = entries[index];
            BinaryPrimitives.WriteUInt32LittleEndian(entry, (uint)Encoding.UTF8.GetByteCount(ssid));
            Encoding.UTF8.GetBytes(ssid, entry.Slice(4, 32));
            new byte[] { 0xAA, 0xBB, 0xCC, 0x00, 0x11, octet }.CopyTo(entry[40..]);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[52..], phy);
            BinaryPrimitives.WriteInt32LittleEndian(entry[56..], rssi);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[92..], khz);
        }
        return buffer;
    }

    [Fact]
    public void ConnectionAttributesBecomeSsidStandardSignalAndRates()
    {
        var connection = WifiAnalysis.ParseConnection(ConnectionBuffer("Casa 5G", 10, 80), rssiDbm: -52, channel: 36)!;
        Assert.Equal("Casa 5G", connection.Ssid);
        Assert.Equal("AA:BB:CC:00:11:22", connection.Bssid);
        Assert.Equal("Wi-Fi 6", connection.Standard);
        Assert.Equal(80, connection.SignalQualityPercent);
        Assert.Equal(-52, connection.RssiDbm);
        Assert.Equal(36, connection.Channel);
        Assert.Equal(WifiBand.Ghz5, connection.Band);
        Assert.Equal(866.7, connection.RxMbps);
        Assert.Equal(780, connection.TxMbps);
        Assert.Equal(-60, WifiAnalysis.ParseConnection(ConnectionBuffer("x", 8, 80))!.RssiDbm);
    }

    [Fact]
    public void ShortOrInconsistentBuffersAreRejected()
    {
        Assert.Null(WifiAnalysis.ParseConnection(new byte[100]));
        Assert.Null(WifiAnalysis.ParseConnection(ConnectionBuffer("x", 8, 101)));
        var longSsid = ConnectionBuffer("x", 8, 50);
        BinaryPrimitives.WriteUInt32LittleEndian(longSsid.AsSpan(520), 33);
        Assert.Null(WifiAnalysis.ParseConnection(longSsid));
        Assert.Empty(WifiAnalysis.ParseBssList(new byte[4]));
        var lying = BssList(("a", 1, -50, 2_412_000, 7));
        BinaryPrimitives.WriteUInt32LittleEndian(lying.AsSpan(4), 5);
        Assert.Empty(WifiAnalysis.ParseBssList(lying));
    }

    [Theory]
    [InlineData(2412, 1, WifiBand.Ghz24)]
    [InlineData(2472, 13, WifiBand.Ghz24)]
    [InlineData(2484, 14, WifiBand.Ghz24)]
    [InlineData(5180, 36, WifiBand.Ghz5)]
    [InlineData(5825, 165, WifiBand.Ghz5)]
    [InlineData(5955, 1, WifiBand.Ghz6)]
    [InlineData(6415, 93, WifiBand.Ghz6)]
    public void FrequencyBecomesChannelAndBand(int mhz, int channel, WifiBand band)
    {
        Assert.Equal(band, WifiAnalysis.BandOfFrequency(mhz));
        Assert.Equal(channel, WifiAnalysis.ChannelOfFrequency(mhz));
    }

    [Theory]
    [InlineData(2413)]
    [InlineData(3500)]
    [InlineData(5001)]
    [InlineData(0)]
    public void FrequenciesOffTheChannelGridHaveNoChannel(int mhz) => Assert.Null(WifiAnalysis.ChannelOfFrequency(mhz));

    [Theory]
    [InlineData(4u, "802.11a")]
    [InlineData(6u, "802.11g")]
    [InlineData(7u, "Wi-Fi 4")]
    [InlineData(8u, "Wi-Fi 5")]
    [InlineData(10u, "Wi-Fi 6")]
    [InlineData(11u, "Wi-Fi 7")]
    [InlineData(99u, "?")]
    public void PhyTypeBecomesTheWifiGeneration(uint phy, string expected) => Assert.Equal(expected, WifiAnalysis.Standard(phy));

    [Fact]
    public void ScanListGivesNeighboursAndTheConnectedAccessPointFixesBandAndChannel()
    {
        var list = WifiAnalysis.ParseBssList(BssList(("Casa", 0x22, -52, 5_955_000, 10), ("Vizinho", 0x01, -60, 5_955_000, 8),
            ("Casa", 0x23, -45, 2_437_000, 7)));
        Assert.Equal([WifiBand.Ghz6, WifiBand.Ghz6, WifiBand.Ghz24], list.Select(network => network.Band));
        Assert.Equal([1, 1, 6], list.Select(network => network.Channel));

        var connection = WifiAnalysis.ParseConnection(ConnectionBuffer("Casa", 10, 96), rssiDbm: null, channel: 1)!;
        Assert.Equal(WifiBand.Ghz24, connection.Band);
        var fixedUp = WifiAnalysis.WithBand(connection, list);
        Assert.Equal((WifiBand.Ghz6, 1), (fixedUp.Band, fixedUp.Channel));
        Assert.Single(new WifiReport(fixedUp, list).SameChannel);
    }

    [Fact]
    public void FindingsFlagWeakSignalBetterBandAndCrowdedChannel()
    {
        var neighbours = Enumerable.Range(0, 4).Select(index => ($"Vizinho {index}", (byte)(index + 1), -70, 2_437_000u, 7u))
            .Append(("Casa", (byte)0x80, -55, 5_180_000u, 10u)).ToArray();
        var list = WifiAnalysis.ParseBssList(BssList(neighbours));
        var connection = new WifiConnection("Casa", "AA:BB:CC:00:11:22", "Wi-Fi 5", 40, -80, 6, WifiBand.Ghz24, 100, 90);
        var findings = WifiAnalysis.Evaluate(new WifiReport(connection, list));
        Assert.Equal(["wifi-weak-signal", "wifi-better-band", "wifi-congested-channel"], findings.Select(finding => finding.Id));
        Assert.Equal(Severity.Warning, findings[0].Severity);
        Assert.All(findings, finding => Assert.False(string.IsNullOrWhiteSpace(finding.Recommendation)));

        var healthy = connection with { RssiDbm = -50, Band = WifiBand.Ghz5, Channel = 36 };
        Assert.Empty(WifiAnalysis.Evaluate(new WifiReport(healthy, [])));
        var borderline = connection with { RssiDbm = -70 };
        Assert.Equal(Severity.Info, WifiAnalysis.Evaluate(new WifiReport(borderline, []))[0].Severity);
    }

    [Fact]
    public void SummaryNamesStandardBandChannelAndSignal()
    {
        var connection = new WifiConnection("Casa", "AA", "Wi-Fi 6", 90, -52, 36, WifiBand.Ghz5, null, null);
        Assert.Equal("Wi-Fi 6 · 5 GHz · canal 36 · -52 dBm", WifiAnalysis.Summary(connection));
        Assert.Equal("Wi-Fi 4", WifiAnalysis.Summary(connection with { Standard = "Wi-Fi 4", Band = WifiBand.Unknown, Channel = null, RssiDbm = null }));
    }
}
