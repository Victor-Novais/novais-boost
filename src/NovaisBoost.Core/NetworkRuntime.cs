using System.Buffers.Binary;

namespace NovaisBoost.Core;

public sealed record UpnpNatSnapshot(bool Available, int? StaticPortMappingCount);

public sealed record StunMappedEndpoint(string Address, int Port);

public sealed record NatUpnpReport(UpnpNatSnapshot Upnp, StunMappedEndpoint? Stun, bool StunQueried = false);

public static class NatUpnpAnalysis
{
    public static string Summary(NatUpnpReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var upnp = report.Upnp is { Available: true, StaticPortMappingCount: >= 0 } snapshot
            ? Strings.T("network.upnpMappings", snapshot.StaticPortMappingCount.Value)
            : Strings.T("network.upnpUnavailable");
        var stun = report.Stun is not null ? Strings.T("network.stunMappingObserved") :
            report.StunQueried ? Strings.T("network.stunNoResponseShort") : Strings.T("network.stunNotRequested");
        return $"{upnp}; {stun}";
    }
}

/// <summary>Parses only the mapped endpoint from a STUN Binding Success Response.</summary>
public static class StunMessageCodec
{
    private const uint MagicCookie = 0x2112A442;
    private const ushort MappedAddress = 0x0001;
    private const ushort XorMappedAddress = 0x0020;

    public static bool TryParseMappedEndpoint(ReadOnlySpan<byte> message, ReadOnlySpan<byte> transactionId,
        out StunMappedEndpoint? endpoint)
    {
        endpoint = null;
        if (transactionId.Length != 12 || message.Length < 20 || (message[0] & 0xC0) != 0 ||
            BinaryPrimitives.ReadUInt16BigEndian(message) != 0x0101 ||
            BinaryPrimitives.ReadUInt32BigEndian(message[4..]) != MagicCookie ||
            !message.Slice(8, 12).SequenceEqual(transactionId))
            return false;

        var bodyLength = BinaryPrimitives.ReadUInt16BigEndian(message[2..]);
        if ((bodyLength & 3) != 0 || bodyLength != message.Length - 20)
            return false;

        ReadOnlySpan<byte> mapped = default;
        ReadOnlySpan<byte> xorMapped = default;
        var offset = 20;
        while (offset < message.Length)
        {
            if (message.Length - offset < 4)
                return false;
            var type = BinaryPrimitives.ReadUInt16BigEndian(message[offset..]);
            var length = BinaryPrimitives.ReadUInt16BigEndian(message[(offset + 2)..]);
            offset += 4;
            if (length > message.Length - offset)
                return false;
            if (type == XorMappedAddress)
                xorMapped = message.Slice(offset, length);
            else if (type == MappedAddress)
                mapped = message.Slice(offset, length);
            var padded = (length + 3) & ~3;
            if (padded > message.Length - offset)
                return false;
            offset += padded;
        }

        if (TryDecodeAddress(xorMapped, true, message.Slice(4, 4), message.Slice(8, 12), out endpoint))
            return true;
        return TryDecodeAddress(mapped, false, message.Slice(4, 4), message.Slice(8, 12), out endpoint);
    }

    private static bool TryDecodeAddress(ReadOnlySpan<byte> attribute, bool xor, ReadOnlySpan<byte> cookie,
        ReadOnlySpan<byte> transactionId, out StunMappedEndpoint? endpoint)
    {
        endpoint = null;
        if (attribute.Length < 4 || attribute[0] != 0)
            return false;
        var family = attribute[1];
        var addressLength = family switch { 0x01 => 4, 0x02 => 16, _ => 0 };
        if (addressLength == 0 || attribute.Length != 4 + addressLength)
            return false;
        var port = BinaryPrimitives.ReadUInt16BigEndian(attribute[2..]);
        var address = attribute.Slice(4, addressLength).ToArray();
        if (xor)
        {
            port ^= (ushort)(MagicCookie >> 16);
            for (var index = 0; index < address.Length; index++)
                address[index] ^= index < 4 ? cookie[index] : transactionId[index - 4];
        }
        if (port == 0)
            return false;
        endpoint = new StunMappedEndpoint(new System.Net.IPAddress(address).ToString(), port);
        return true;
    }
}

public sealed record WlanScanReport(TimeSpan Duration, bool GameProcessObserved, int ScansDuringGame,
    IReadOnlyList<Finding> Findings);

/// <summary>Counts only the local WLAN AutoConfig scan-request event while a known game process is active.</summary>
public sealed class WlanScanAccumulator
{
    public static readonly Guid ProviderId = new("9580d7dd-0379-4658-9870-d5be7d52d6de");
    public const int ScanRequestEventId = 14041;
    private readonly List<double> _timestamps = [];
    private bool _gameObserved;

    public void ObserveGameProcess(bool running) => _gameObserved |= running;

    public void Add(Guid providerId, int eventId, bool gameProcessRunning, double timestampMicroseconds)
    {
        if (gameProcessRunning)
            _gameObserved = true;
        if (providerId == ProviderId && eventId == ScanRequestEventId && gameProcessRunning &&
            double.IsFinite(timestampMicroseconds) && timestampMicroseconds >= 0)
            _timestamps.Add(timestampMicroseconds);
    }

    public WlanScanReport Build(TimeSpan duration)
    {
        var limit = duration.TotalMilliseconds * 1000;
        var scans = _timestamps.Count(timestamp => timestamp <= limit);
        IReadOnlyList<Finding> findings = scans == 0 ? Array.Empty<Finding>() :
            [new Finding("wifi-scan-during-game", Severity.Info, Strings.T("network.wlanScanTitle"),
                Strings.T("network.wlanScanDetail", scans), Strings.T("network.wlanScanAdvice"),
                "Microsoft-Windows-WLAN-AutoConfig ETW event 14041 (local provider manifest)")];
        return new WlanScanReport(duration, _gameObserved, scans, findings);
    }
}
