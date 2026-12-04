using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace NovaisBoost.Core;

public enum WifiBand { Unknown, Ghz24, Ghz5, Ghz6 }

/// <summary>The access point this adapter is connected to (WLAN_CONNECTION_ATTRIBUTES + RSSI + channel).</summary>
/// <param name="Standard">"Wi-Fi 4" to "Wi-Fi 7", or the legacy letter name ("802.11g").</param>
/// <param name="SignalQualityPercent">WLAN_SIGNAL_QUALITY, 0–100 (Windows maps it linearly to -100..-50 dBm).</param>
public sealed record WifiConnection(string Ssid, string Bssid, string Standard, int SignalQualityPercent, int? RssiDbm, int? Channel,
    WifiBand Band, double? RxMbps, double? TxMbps);

/// <summary>One access point seen in the last scan (WLAN_BSS_ENTRY).</summary>
public sealed record WifiNetwork(string Ssid, string Bssid, int RssiDbm, int CenterFrequencyMhz, int Channel, WifiBand Band, string Standard);

public sealed record WifiReport(WifiConnection Connection, IReadOnlyList<WifiNetwork> Networks)
{
    /// <summary>Networks on the same channel as the connection, not counting the connected access point itself.</summary>
    public IReadOnlyList<WifiNetwork> SameChannel => Connection.Channel is not { } channel ? [] :
        Networks.Where(network => network.Band == Connection.Band && network.Channel == channel &&
            !string.Equals(network.Bssid, Connection.Bssid, StringComparison.OrdinalIgnoreCase)).ToArray();

    /// <summary>On 2.4 GHz channels 5 apart still overlap (20 MHz wide, 5 MHz spacing): count the networks within ±4 channels.</summary>
    public IReadOnlyList<WifiNetwork> Overlapping => Connection.Channel is not { } channel || Connection.Band != WifiBand.Ghz24 ? SameChannel :
        Networks.Where(network => network.Band == WifiBand.Ghz24 && Math.Abs(network.Channel - channel) <= 4 &&
            !string.Equals(network.Bssid, Connection.Bssid, StringComparison.OrdinalIgnoreCase)).ToArray();

    /// <summary>The same SSID on 5 or 6 GHz, stronger than this threshold: a better band the PC is not using.</summary>
    public WifiNetwork? BetterBand => Connection.Band != WifiBand.Ghz24 ? null :
        Networks.Where(network => network.Band is WifiBand.Ghz5 or WifiBand.Ghz6 && network.Ssid == Connection.Ssid &&
            network.RssiDbm >= WifiAnalysis.UsableBandDbm).MaxBy(network => network.RssiDbm);
}

/// <summary>
/// F37.1 (NW-09): reads the byte buffers returned by the Native Wifi API (wlanapi.h). The layouts follow the structures
/// documented by Microsoft; every parser rejects a short or inconsistent buffer instead of guessing.
/// </summary>
public static class WifiAnalysis
{
    /// <summary>At or above this level a 5/6 GHz network of the same SSID is a good alternative to 2.4 GHz.</summary>
    public const int UsableBandDbm = -67;

    /// <summary>Below this the link is weak for competitive play (Cisco and Microsoft guides use -67 dBm for real-time apps).</summary>
    public const int WeakDbm = -67;

    public const int VeryWeakDbm = -75;

    /// <summary>This many other access points on the same channel (or overlapping on 2.4 GHz) count as congestion.</summary>
    public const int CongestedNetworks = 3;

    // WLAN_CONNECTION_ATTRIBUTES: state(4) mode(4) profile WCHAR[256](512), then WLAN_ASSOCIATION_ATTRIBUTES.
    private const int AssociationOffset = 520;
    private const int ConnectionMinimum = AssociationOffset + 68;

    // WLAN_BSS_LIST: total size(4) count(4), then 360-byte WLAN_BSS_ENTRY structures.
    private const int BssHeader = 8;
    internal const int BssEntrySize = 360;

    public static WifiConnection? ParseConnection(ReadOnlySpan<byte> attributes, int? rssiDbm = null, int? channel = null)
    {
        if (attributes.Length < ConnectionMinimum)
            return null;
        var association = attributes[AssociationOffset..];
        if (Ssid(association) is not { } ssid)
            return null;
        var phy = BinaryPrimitives.ReadUInt32LittleEndian(association[48..]);
        var quality = (int)BinaryPrimitives.ReadUInt32LittleEndian(association[56..]);
        if (quality > 100)
            return null;
        return new WifiConnection(ssid, Mac(association.Slice(40, 6)), Standard(phy), quality, rssiDbm ?? QualityToDbm(quality), channel,
            channel is { } known ? BandOfChannel(known) : WifiBand.Unknown, Rate(association, 60), Rate(association, 64));
    }

    /// <summary>Windows reports the link rates in kbit/s.</summary>
    private static double? Rate(ReadOnlySpan<byte> data, int offset) =>
        BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]) is var kbps and > 0 ? kbps / 1000d : null;

    public static IReadOnlyList<WifiNetwork> ParseBssList(ReadOnlySpan<byte> list)
    {
        if (list.Length < BssHeader)
            return [];
        var count = BinaryPrimitives.ReadUInt32LittleEndian(list[4..]);
        if (count > (list.Length - BssHeader) / BssEntrySize)
            return [];
        var networks = new List<WifiNetwork>((int)count);
        for (var index = 0; index < count; index++)
        {
            var entry = list.Slice(BssHeader + index * BssEntrySize, BssEntrySize);
            var mhz = (int)(BinaryPrimitives.ReadUInt32LittleEndian(entry[92..]) / 1000);
            var band = BandOfFrequency(mhz);
            if (Ssid(entry) is not { } ssid || ChannelOfFrequency(mhz) is not { } channel)
                continue;
            networks.Add(new WifiNetwork(ssid, Mac(entry.Slice(40, 6)), BinaryPrimitives.ReadInt32LittleEndian(entry[56..]), mhz, channel, band,
                Standard(BinaryPrimitives.ReadUInt32LittleEndian(entry[52..]))));
        }
        return networks;
    }

    /// <summary>DOT11_SSID: length(4) + up to 32 bytes. A hidden network has length 0; an invalid length rejects the entry.</summary>
    private static string? Ssid(ReadOnlySpan<byte> data)
    {
        var length = BinaryPrimitives.ReadUInt32LittleEndian(data);
        return length > 32 ? null : length == 0 ? "" : Encoding.UTF8.GetString(data.Slice(4, (int)length));
    }

    private static string Mac(ReadOnlySpan<byte> bytes) => string.Join(':', bytes.ToArray().Select(value => value.ToString("X2", CultureInfo.InvariantCulture)));

    /// <summary>DOT11_PHY_TYPE (windot11.h): 4 = 802.11a, 5 = b, 6 = g, 7 = HT (Wi-Fi 4), 8 = VHT (Wi-Fi 5), 10 = HE (Wi-Fi 6), 11 = EHT (Wi-Fi 7).</summary>
    public static string Standard(uint phyType) => phyType switch
    {
        4 => "802.11a", 5 => "802.11b", 6 => "802.11g", 7 => "Wi-Fi 4", 8 => "Wi-Fi 5", 9 => "802.11ad", 10 => "Wi-Fi 6", 11 => "Wi-Fi 7", _ => "?"
    };

    /// <summary>WLAN_SIGNAL_QUALITY: 0 is -100 dBm or worse, 100 is -50 dBm or better, linear in between (Microsoft documentation).</summary>
    public static int QualityToDbm(int quality) => -100 + quality / 2;

    public static WifiBand BandOfFrequency(int mhz) => mhz switch
    {
        >= 2400 and <= 2500 => WifiBand.Ghz24,
        >= 4900 and <= 5895 => WifiBand.Ghz5,
        >= 5925 and <= 7125 => WifiBand.Ghz6,
        _ => WifiBand.Unknown
    };

    /// <summary>IEEE 802.11 channel numbering: 2.4 GHz (2407 + 5n, channel 14 at 2484), 5 GHz (5000 + 5n) and 6 GHz (5950 + 5n).</summary>
    public static int? ChannelOfFrequency(int mhz) => BandOfFrequency(mhz) switch
    {
        WifiBand.Ghz24 => mhz == 2484 ? 14 : (mhz - 2407) % 5 == 0 ? (mhz - 2407) / 5 : null,
        WifiBand.Ghz5 => (mhz - 5000) % 5 == 0 ? (mhz - 5000) / 5 : null,
        WifiBand.Ghz6 => (mhz - 5950) % 5 == 0 ? (mhz - 5950) / 5 : null,
        _ => null
    };

    /// <summary>
    /// The channel number alone cannot tell 5 GHz channel 36 from 6 GHz channel 37+ in every case; the BSS list has the frequency.
    /// For the connected adapter, channels 1–14 are 2.4 GHz and 36–177 are 5 GHz unless the RSSI query says otherwise; 6 GHz is
    /// recognized from the BSS entry of the connected access point (see <see cref="WithBand"/>).
    /// </summary>
    public static WifiBand BandOfChannel(int channel) => channel switch
    {
        >= 1 and <= 14 => WifiBand.Ghz24,
        >= 36 and <= 177 => WifiBand.Ghz5,
        _ => WifiBand.Unknown
    };

    /// <summary>Takes band and channel from the BSS entry of the connected access point, which carries the real frequency.</summary>
    public static WifiConnection WithBand(WifiConnection connection, IReadOnlyList<WifiNetwork> networks) =>
        networks.FirstOrDefault(network => string.Equals(network.Bssid, connection.Bssid, StringComparison.OrdinalIgnoreCase)) is { } own
            ? connection with { Band = own.Band, Channel = own.Channel, RssiDbm = connection.RssiDbm ?? own.RssiDbm }
            : connection;

    public static string BandName(WifiBand band) => band switch
    {
        WifiBand.Ghz24 => "2,4 GHz", WifiBand.Ghz5 => "5 GHz", WifiBand.Ghz6 => "6 GHz", _ => "?"
    };

    /// <summary>NW-09 text, for example "Wi-Fi 6 · 5 GHz · canal 36 · -52 dBm".</summary>
    public static string Summary(WifiConnection connection) => string.Join(" · ", new[]
    {
        connection.Standard, BandName(connection.Band), connection.Channel is { } channel ? $"canal {channel}" : null,
        connection.RssiDbm is { } dbm ? $"{dbm} dBm" : null
    }.OfType<string>().Where(part => part != "?"));

    public static IReadOnlyList<Finding> Evaluate(WifiReport report)
    {
        var findings = new List<Finding>();
        var connection = report.Connection;
        if (connection.RssiDbm is { } dbm && dbm < WeakDbm)
            findings.Add(new Finding("wifi-weak-signal", dbm < VeryWeakDbm ? Severity.Warning : Severity.Info,
                Strings.T("wifi.weakTitle", dbm), Strings.T("wifi.weakDetail", dbm, WeakDbm), Strings.T("wifi.weakAdvice"),
                "WlanQueryInterface (RSSI)"));
        if (report.BetterBand is { } better)
            findings.Add(new Finding("wifi-better-band", Severity.Info, Strings.T("wifi.bandTitle", BandName(better.Band), better.RssiDbm),
                Strings.T("wifi.bandDetail", connection.Ssid, BandName(better.Band), better.Channel), Strings.T("wifi.bandAdvice"),
                "WlanGetNetworkBssList"));
        var crowd = report.Overlapping;
        if (crowd.Count >= CongestedNetworks)
            findings.Add(new Finding("wifi-congested-channel", Severity.Info, Strings.T("wifi.channelTitle", connection.Channel ?? 0, crowd.Count),
                Strings.T("wifi.channelDetail", crowd.Count, BandName(connection.Band)), Strings.T("wifi.channelAdvice"), "WlanGetNetworkBssList"));
        return findings;
    }
}
