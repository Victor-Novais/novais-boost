using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace NovaisBoost.Core;

/// <summary>Where on the way to the server a hop is: this home, the internet provider and its transit, or the game server.</summary>
public enum NetworkSegment { Home, Provider, Server }

/// <param name="Address">The router that answered; null when no probe of this hop was answered.</param>
public sealed record TracerouteHop(int Ttl, string? Address, int Sent, int Received, double AverageMs, double MaxMs)
{
    public double LossPercent => Sent == 0 ? 0 : 100d * (Sent - Received) / Sent;
    public bool Responded => Received > 0 && Address is not null;
}

/// <param name="Reached">The last hop is the target itself (an echo reply, not a time-exceeded message).</param>
public sealed record TracerouteReport(string Target, IReadOnlyList<TracerouteHop> Hops, bool Reached);

/// <summary>
/// F37.2 (NW-10): reads an ICMP traceroute. A router that does not answer, or answers slowly, is usually only rate-limiting
/// ICMP aimed at itself. So loss counts as a problem only when it starts at a hop and continues on every later hop that answers
/// (and at the destination); the segment of the first such hop tells whether to look at home, at the provider or at the server.
/// </summary>
public static class TracerouteAnalysis
{
    /// <summary>Loss at or above this share of the probes of a hop is a loss.</summary>
    public const double LossPercentThreshold = 10;

    /// <summary>A rise of this much between two answering hops, kept up to the destination, is a latency jump.</summary>
    public const double LatencyJumpMs = 40;

    public static bool IsPrivate(string address)
    {
        if (!IPAddress.TryParse(address, out var ip))
            return false;
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || (ip.GetAddressBytes()[0] & 0xFE) == 0xFC;
        var bytes = ip.GetAddressBytes();
        return bytes[0] == 10 || bytes[0] == 172 && bytes[1] is >= 16 and <= 31 || bytes[0] == 192 && bytes[1] == 168 || bytes[0] == 169 && bytes[1] == 254;
    }

    /// <summary>The home network is at most two hops (the router, or modem + router with double NAT).</summary>
    public const int HomeHops = 2;

    /// <summary>
    /// A private address within the first <see cref="HomeHops"/> hops is the home network. Later private addresses (providers number
    /// their own routers privately) and the carrier-grade NAT range 100.64/10 belong to the provider.
    /// </summary>
    public static NetworkSegment SegmentOf(TracerouteHop hop, bool isDestination) =>
        isDestination ? NetworkSegment.Server : hop.Ttl <= HomeHops && hop.Address is { } address && IsPrivate(address) ? NetworkSegment.Home : NetworkSegment.Provider;

    public static NetworkSegment SegmentOf(TracerouteReport report, int index) => SegmentOf(report.Hops[index], report.Reached && index == report.Hops.Count - 1);

    /// <summary>Index of the first hop where loss starts and never stops again; null when the loss is not persistent (or absent).</summary>
    public static int? PersistentLossHop(TracerouteReport report)
    {
        for (var index = 0; index < report.Hops.Count; index++)
        {
            var hop = report.Hops[index];
            if (!hop.Responded || hop.LossPercent < LossPercentThreshold)
                continue;
            var persists = report.Hops.Skip(index + 1).Where(later => later.Responded).All(later => later.LossPercent >= LossPercentThreshold) &&
                (!report.Reached || report.Hops[^1].LossPercent >= LossPercentThreshold);
            if (persists)
                return index;
        }
        return null;
    }

    /// <summary>Index of the first answering hop whose latency is at least <see cref="LatencyJumpMs"/> above the previous answering hop and stays there.</summary>
    public static int? LatencyJumpHop(TracerouteReport report)
    {
        var answering = Enumerable.Range(0, report.Hops.Count).Where(index => report.Hops[index].Responded).ToArray();
        for (var position = 1; position < answering.Length; position++)
        {
            var before = report.Hops[answering[position - 1]].AverageMs;
            var at = answering[position];
            if (report.Hops[at].AverageMs - before < LatencyJumpMs)
                continue;
            if (answering.Skip(position).All(index => report.Hops[index].AverageMs - before >= LatencyJumpMs * 0.75))
                return at;
        }
        return null;
    }

    public static IReadOnlyList<Finding> Evaluate(TracerouteReport report)
    {
        var findings = new List<Finding>();
        if (report.Hops.Count == 0)
            return findings;
        if (PersistentLossHop(report) is { } loss)
        {
            var hop = report.Hops[loss];
            var segment = SegmentOf(report, loss);
            findings.Add(new Finding($"route-loss-{SegmentId(segment)}", Severity.Warning,
                Strings.T("route.lossTitle", hop.Ttl, hop.Address ?? "?", hop.LossPercent), Strings.T($"route.lossDetail.{SegmentId(segment)}"),
                Strings.T($"route.lossAdvice.{SegmentId(segment)}"), "ICMP traceroute"));
        }
        if (LatencyJumpHop(report) is { } jump)
        {
            var hop = report.Hops[jump];
            var segment = SegmentOf(report, jump);
            findings.Add(new Finding($"route-latency-{SegmentId(segment)}", Severity.Info, Strings.T("route.jumpTitle", hop.Ttl, hop.Address ?? "?", hop.AverageMs),
                Strings.T($"route.jumpDetail.{SegmentId(segment)}"), Strings.T($"route.lossAdvice.{SegmentId(segment)}"), "ICMP traceroute"));
        }
        if (!report.Reached)
            findings.Add(new Finding("route-not-reached", Severity.Info, Strings.T("route.silentTitle"), Strings.T("route.silentDetail"),
                Strings.T("route.silentAdvice"), "ICMP traceroute"));
        return findings;
    }

    public static string SegmentId(NetworkSegment segment) => segment switch
    {
        NetworkSegment.Home => "home", NetworkSegment.Server => "server", _ => "provider"
    };

    /// <summary>NW-10 text: "12 saltos · destino 28 ms · perda persistente no salto 5".</summary>
    public static string Summary(TracerouteReport report)
    {
        var parts = new List<string> { Strings.T("route.hops", report.Hops.Count) };
        if (report.Reached && report.Hops[^1] is { Responded: true } last)
            parts.Add(Strings.T("route.destination", last.AverageMs));
        parts.Add(PersistentLossHop(report) is { } loss ? Strings.T("route.persistentLoss", report.Hops[loss].Ttl) :
            Strings.T("route.noLoss", report.Hops.Max(hop => hop.LossPercent)));
        return string.Join(" · ", parts);
    }

    public static string Describe(TracerouteHop hop, NetworkSegment segment) => string.Join(" · ", new[]
    {
        hop.Ttl.ToString(CultureInfo.InvariantCulture), hop.Address ?? "*", Strings.T("route.segment." + SegmentId(segment)),
        hop.Responded ? hop.AverageMs.ToString("0.0", CultureInfo.GetCultureInfo(Strings.Language)) + " ms" : "—",
        hop.LossPercent.ToString("0", CultureInfo.GetCultureInfo(Strings.Language)) + "%"
    });
}
