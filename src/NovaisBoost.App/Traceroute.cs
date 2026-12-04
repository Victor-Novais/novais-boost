using System.Net;
using System.Net.NetworkInformation;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <param name="Reached">An echo reply: the packet got to the target itself.</param>
internal readonly record struct TraceProbeResult(bool Answered, bool Reached, IPAddress? From, double Milliseconds);

internal interface ITraceProbe
{
    /// <summary>One ICMP echo with the given TTL. An answer is an echo reply (the target) or a time-exceeded message (a router).</summary>
    TraceProbeResult Send(IPAddress target, int ttl, int timeoutMs);
}

/// <summary>F37.2 (NW-10): ICMP traceroute. It only sends echo requests with a growing TTL; nothing on this PC is changed.</summary>
internal static class TracerouteRunner
{
    public const int MaxHops = 30;
    public const int ProbesPerHop = 4;
    public const int TimeoutMs = 900;

    /// <summary>After this many silent hops in a row the trace stops: the route is filtered and more hops will not answer either.</summary>
    public const int MaxSilentHops = 5;

    public static TracerouteReport Run(string host, ITraceProbe? probe = null, Func<string, IPAddress?>? resolve = null,
        int maxHops = MaxHops, int probes = ProbesPerHop, CancellationToken cancel = default)
    {
        probe ??= WindowsTraceProbe.Instance;
        var target = (resolve ?? ResolveIPv4)(host) ?? throw new InvalidOperationException(Strings.T("route.unresolved", host));
        var hops = new List<TracerouteHop>();
        var reached = false;
        var silent = 0;
        for (var ttl = 1; ttl <= maxHops && !reached && silent < MaxSilentHops && !cancel.IsCancellationRequested; ttl++)
        {
            var answers = new List<TraceProbeResult>();
            for (var attempt = 0; attempt < probes && !cancel.IsCancellationRequested; attempt++)
            {
                var result = probe.Send(target, ttl, TimeoutMs);
                if (result.Answered)
                    answers.Add(result);
            }
            silent = answers.Count == 0 ? silent + 1 : 0;
            reached = answers.Any(answer => answer.Reached);
            var address = answers.Where(answer => answer.From is not null).GroupBy(answer => answer.From!.ToString()).OrderByDescending(group => group.Count())
                .Select(group => group.Key).FirstOrDefault();
            hops.Add(new TracerouteHop(ttl, address, probes, answers.Count, answers.Count == 0 ? 0 : answers.Average(answer => answer.Milliseconds),
                answers.Count == 0 ? 0 : answers.Max(answer => answer.Milliseconds)));
        }
        while (hops.Count > 0 && !hops[^1].Responded && !reached)
            hops.RemoveAt(hops.Count - 1);
        return new TracerouteReport(host, hops, reached);
    }

    internal static IPAddress? ResolveIPv4(string host)
    {
        if (IPAddress.TryParse(host, out var literal))
            return literal;
        try
        {
            return Dns.GetHostAddresses(host).FirstOrDefault(address => address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
        }
        catch (System.Net.Sockets.SocketException)
        {
            return null;
        }
    }
}

internal sealed class WindowsTraceProbe : ITraceProbe
{
    public static readonly WindowsTraceProbe Instance = new();
    private static readonly byte[] Payload = new byte[32];

    private WindowsTraceProbe() { }

    public TraceProbeResult Send(IPAddress target, int ttl, int timeoutMs)
    {
        try
        {
            using var ping = new Ping();
            var reply = ping.Send(target, timeoutMs, Payload, new PingOptions(ttl, dontFragment: true));
            return reply.Status switch
            {
                IPStatus.Success => new(true, true, reply.Address, reply.RoundtripTime),
                IPStatus.TtlExpired or IPStatus.TimeExceeded => new(true, false, reply.Address, reply.RoundtripTime),
                _ => default
            };
        }
        catch (PingException)
        {
            return default;
        }
    }
}
