using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record NetworkProbeAdapter(string Id, string Name, bool Wireless, IPAddress? Gateway, string[] DnsAddresses);

internal interface INetworkDiagnostics
{
    NetworkProbeAdapter? FindAdapter();
    PingStats Ping(string host, int count, int intervalMs);
    (PingStats Idle, PingStats Loaded, double DownloadMbps) Bufferbloat();
    IReadOnlyList<DnsResult> BenchmarkDns(NetworkProbeAdapter? adapter);
    IReadOnlyList<(string Name, PingStats Stats)> ValveRelays(int appId);
    PingStats Tcp(string host, int port);

    /// <summary>Latency and speed under an upload load, compared with the idle ping of <see cref="Bufferbloat"/>; null when not measured.</summary>
    (PingStats Loaded, double UploadMbps)? BufferbloatUpload(PingStats idle) => null;

    /// <summary>Address of the Valve relay with the lowest ping, or null (default for fakes that do not measure).</summary>
    string? ClosestValveRelay(int appId) => null;

    /// <summary>ICMP traceroute to <paramref name="host"/>, or null when the implementation does not trace.</summary>
    TracerouteReport? Trace(string host, CancellationToken cancel = default) => null;

    UpnpNatSnapshot ReadUpnpNat() => new(false, null);

    StunMappedEndpoint? StunMapping(string host, int port, TimeSpan timeout) => null;

    WlanScanReport CaptureWlanScans(TimeSpan duration, IReadOnlyList<GameDefinition> games, IActionLog log) =>
        new(duration, false, 0, []);
}

internal sealed class WindowsNetworkDiagnostics : INetworkDiagnostics
{
    public static readonly WindowsNetworkDiagnostics Instance = new();
    private WindowsNetworkDiagnostics() { }

    public NetworkProbeAdapter? FindAdapter()
    {
        var adapter = NetworkTools.ActiveAdapter();
        return adapter is null ? null : new NetworkProbeAdapter(adapter.Id, adapter.Name,
            adapter.NetworkInterfaceType == NetworkInterfaceType.Wireless80211, NetworkTools.Gateway(adapter), NetworkTools.DnsAddresses(adapter));
    }

    public PingStats Ping(string host, int count, int intervalMs) => NetworkTools.Ping(host, count, intervalMs);
    public (PingStats Idle, PingStats Loaded, double DownloadMbps) Bufferbloat() => NetworkTools.Bufferbloat();
    public IReadOnlyList<DnsResult> BenchmarkDns(NetworkProbeAdapter? adapter) => NetworkTools.BenchmarkDns(adapter?.DnsAddresses ?? [], NetworkTools.Query);
    public IReadOnlyList<(string Name, PingStats Stats)> ValveRelays(int appId) => GameNetwork.ValveRelays(appId);
    public PingStats Tcp(string host, int port) => GameNetwork.Tcp(host, port);
    public (PingStats Loaded, double UploadMbps)? BufferbloatUpload(PingStats idle) => NetworkTools.BufferbloatUpload(idle);
    public string? ClosestValveRelay(int appId) => GameNetwork.ClosestRelay(appId);
    public TracerouteReport? Trace(string host, CancellationToken cancel = default) => TracerouteRunner.Run(host, cancel: cancel);
    public UpnpNatSnapshot ReadUpnpNat() => NetworkTools.ReadUpnpNat();
    public StunMappedEndpoint? StunMapping(string host, int port, TimeSpan timeout) => NetworkTools.StunMapping(host, port, timeout);
    public WlanScanReport CaptureWlanScans(TimeSpan duration, IReadOnlyList<GameDefinition> games, IActionLog log) =>
        WlanAutoConfigTrace.Capture(duration, games, log);
}

internal static class LatencyProbe
{
    private static readonly string[] Paths = [PerfCounterSource.DpcTime, PerfCounterSource.InterruptTime,
        PerfCounterSource.DpcRate, PerfCounterSource.InterruptRate];

    /// <summary>Samples DPC/ISR load for the whole system (all processors) plus the current timer resolution.</summary>
    public static LatencySample Measure(TimeSpan duration, CancellationToken cancel = default)
    {
        using var counters = PdhCounterQuery.Open(Paths)
            ?? throw new InvalidOperationException(Strings.T("memory.perfUnavailable"));
        var samples = new List<(double Dpc, double Isr, double DpcRate, double IsrRate)>();
        var elapsed = Stopwatch.StartNew();
        var interval = TimeSpan.FromMilliseconds(500);
        while (elapsed.Elapsed + interval <= duration && !cancel.WaitHandle.WaitOne(interval))
        {
            if (counters.Collect() && counters.Read(PerfCounterSource.DpcTime) is double dpc &&
                counters.Read(PerfCounterSource.InterruptTime) is double isr && counters.Read(PerfCounterSource.DpcRate) is double dpcRate &&
                counters.Read(PerfCounterSource.InterruptRate) is double isrRate)
                samples.Add((dpc, isr, dpcRate, isrRate));
        }
        cancel.ThrowIfCancellationRequested();
        return Summarize(samples, ReadTimerResolution100Ns);
    }

    internal static double? ReadTimerResolutionMs()
    {
        try
        {
            var interval = ReadTimerResolution100Ns();
            return interval == 0 ? null : interval / 10_000d;
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    private static uint ReadTimerResolution100Ns() => NtQueryTimerResolution(out _, out _, out var current) < 0 ? 0 : current;

    internal static LatencySample Summarize(IReadOnlyList<(double Dpc, double Isr, double DpcRate, double IsrRate)> samples, Func<uint> timerResolution)
    {
        if (samples.Count == 0)
            throw new InvalidOperationException(Strings.T("memory.perfUnavailable"));
        return new LatencySample(samples.Average(s => s.Dpc), samples.Max(s => s.Dpc), samples.Average(s => s.Isr), samples.Max(s => s.Isr),
            samples.Average(s => s.DpcRate), samples.Average(s => s.IsrRate), timerResolution() / 10_000d);
    }

    [DllImport("ntdll.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int NtQueryTimerResolution(out uint minimum, out uint maximum, out uint current);
}

internal static class NetworkTools
{
    public static readonly (string Name, string Primary, string Secondary)[] PublicResolvers =
    [
        ("Cloudflare", "1.1.1.1", "1.0.0.1"),
        ("Google", "8.8.8.8", "8.8.4.4"),
        ("Quad9", "9.9.9.9", "149.112.112.112"),
        ("OpenDNS", "208.67.222.222", "208.67.220.220")
    ];

    internal static UpnpNatSnapshot ReadUpnpNat()
    {
        if (!OperatingSystem.IsWindows())
            return new(false, null);
        object? nat = null;
        object? mappings = null;
        try
        {
            var type = Type.GetTypeFromProgID("HNetCfg.NATUPnP");
            if (type is null)
                return new(false, null);
            nat = Activator.CreateInstance(type);
            if (nat is null)
                return new(false, null);
            mappings = nat.GetType().InvokeMember("StaticPortMappingCollection",
                System.Reflection.BindingFlags.GetProperty, null, nat, null, CultureInfo.InvariantCulture);
            if (mappings is null)
                return new(false, null);
            var count = mappings.GetType().InvokeMember("Count",
                System.Reflection.BindingFlags.GetProperty, null, mappings, null, CultureInfo.InvariantCulture);
            return count is not null && int.TryParse(Convert.ToString(count, CultureInfo.InvariantCulture),
                NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) && parsed >= 0
                ? new UpnpNatSnapshot(true, parsed) : new(false, null);
        }
        catch (Exception error) when (error is COMException or InvalidComObjectException or
            System.Reflection.TargetInvocationException or MissingMethodException or MemberAccessException or
            UnauthorizedAccessException or InvalidCastException)
        {
            return new(false, null);
        }
        finally
        {
            if (mappings is not null && Marshal.IsComObject(mappings))
                Marshal.FinalReleaseComObject(mappings);
            if (nat is not null && Marshal.IsComObject(nat))
                Marshal.FinalReleaseComObject(nat);
        }
    }

    internal static StunMappedEndpoint? StunMapping(string host, int port, TimeSpan timeout)
    {
        if (string.IsNullOrWhiteSpace(host) || port is < 1 or > 65535 || timeout <= TimeSpan.Zero)
            return null;
        try
        {
            using var cancel = new CancellationTokenSource(timeout);
            var addresses = Dns.GetHostAddressesAsync(host, cancel.Token).GetAwaiter().GetResult();
            var address = addresses.FirstOrDefault(candidate => candidate.AddressFamily is AddressFamily.InterNetwork or AddressFamily.InterNetworkV6);
            if (address is null)
                return null;
            var peer = new IPEndPoint(address, port);
            using var client = new UdpClient(address.AddressFamily);
            client.Connect(peer);

            Span<byte> transaction = stackalloc byte[12];
            System.Security.Cryptography.RandomNumberGenerator.Fill(transaction);
            var request = new byte[20];
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(request, 0x0001);
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(request.AsSpan(4), 0x2112A442);
            transaction.CopyTo(request.AsSpan(8));
            client.Send(request, request.Length);
            var response = client.ReceiveAsync(cancel.Token).AsTask().GetAwaiter().GetResult();
            return response.RemoteEndPoint.Equals(peer) &&
                StunMessageCodec.TryParseMappedEndpoint(response.Buffer, transaction, out var mapped) ? mapped : null;
        }
        catch (Exception error) when (error is SocketException or OperationCanceledException or IOException or
            ArgumentException or InvalidOperationException or System.Security.SecurityException)
        {
            return null;
        }
    }

    private static readonly string[] Domains =
        ["steampowered.com", "riotgames.com", "epicgames.com", "battle.net", "discord.com", "twitch.tv", "youtube.com", "google.com"];

    public static TweakDefinition DnsTweak(Guid adapterId, string adapterName, (string Name, string Primary, string Secondary) resolver) =>
        new("dns-fastest", $"Usar o DNS {resolver.Name}",
            global::NovaisBoost.Core.Strings.T("legacy.714a90b3b7a99a1a", ((object?)(adapterName) ?? string.Empty), ((object?)(resolver.Primary) ?? string.Empty), ((object?)(resolver.Secondary) ?? string.Empty)),
            "Rede", TweakLevel.Safe, TweakEvidence.Documented, global::NovaisBoost.Core.Strings.T("legacy.d5bed80b551625b9"), false, new TweakCompatibility([], []),
            [new DnsAction(adapterId, adapterName!, [resolver.Primary!, resolver.Secondary!])]);

    public static NetworkInterface? ActiveAdapter() => NetworkInterface.GetAllNetworkInterfaces()
        .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up &&
            adapter.NetworkInterfaceType is NetworkInterfaceType.Ethernet or NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.GigabitEthernet &&
            adapter.GetIPProperties().GatewayAddresses.Any(gateway => gateway.Address.AddressFamily == AddressFamily.InterNetwork))
        .OrderByDescending(adapter => adapter.NetworkInterfaceType != NetworkInterfaceType.Wireless80211)
        .FirstOrDefault();

    public static IPAddress? Gateway(NetworkInterface adapter) => adapter.GetIPProperties().GatewayAddresses
        .Select(gateway => gateway.Address).FirstOrDefault(address => address.AddressFamily == AddressFamily.InterNetwork);

    public static PingStats Ping(string host, int count, int intervalMs = 200, CancellationToken cancel = default)
    {
        using var ping = new Ping();
        return SamplePing(count, () =>
        {
            var reply = ping.Send(host, 1000);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : null;
        }, () => cancel.WaitHandle.WaitOne(intervalMs), cancel);
    }

    internal static PingStats SamplePing(int count, Func<double?> sample, Action wait, CancellationToken cancel)
    {
        var results = new List<double?>();
        for (var index = 0; index < count && !cancel.IsCancellationRequested; index++)
        {
            try
            {
                results.Add(sample());
            }
            catch (PingException)
            {
                results.Add(null);
            }
            wait();
        }
        return NetworkAnalysis.Ping(results);
    }

    /// <summary>Pings 1.1.1.1 idle and while downloading from Cloudflare's speed test endpoint.</summary>
    public static (PingStats Idle, PingStats Loaded, double DownloadMbps) Bufferbloat() =>
        Bufferbloat(() => Ping("1.1.1.1", 20, 100), () => Ping("1.1.1.1", 30, 100), DownloadLoad,
            token => token.WaitHandle.WaitOne(1500), TimeSpan.FromSeconds(20));

    internal static (PingStats Idle, PingStats Loaded, double DownloadMbps) Bufferbloat(Func<PingStats> idleProbe,
        Func<PingStats> loadedProbe, Func<Action<int>, CancellationToken, Task> load, Action<CancellationToken> ramp, TimeSpan duration)
    {
        var idle = idleProbe();
        using var cancel = new CancellationTokenSource(duration);
        long bytes = 0;
        var watch = Stopwatch.StartNew();
        var download = Task.Run(async () =>
        {
            try
            {
                await load(read => Interlocked.Add(ref bytes, read), cancel.Token);
            }
            catch (Exception error) when (error is OperationCanceledException or HttpRequestException or IOException)
            {
                // The download is only load generation; stopping it early is expected.
            }
        });
        ramp(cancel.Token);
        var loaded = loadedProbe();
        var seconds = watch.Elapsed.TotalSeconds;
        cancel.Cancel();
        download.Wait(TimeSpan.FromSeconds(5));
        return (idle, loaded, Interlocked.Read(ref bytes) * 8 / 1_000_000d / Math.Max(seconds, 0.1));
    }

    /// <summary>F37.5: one echo every 500 ms for <paramref name="duration"/>; a lost probe is kept (null) so loss and spikes stay visible.</summary>
    public static IReadOnlyList<NetworkProbeSample> PingTrace(string host, TimeSpan duration, CancellationToken cancel) =>
        PingTrace(duration, () => SinglePing(host), TimeSpan.FromMilliseconds(500), TimeProvider.System, cancel);

    internal static IReadOnlyList<NetworkProbeSample> PingTrace(TimeSpan duration, Func<double?> probe, TimeSpan interval, TimeProvider clock,
        CancellationToken cancel)
    {
        var samples = new List<NetworkProbeSample>();
        var start = clock.GetTimestamp();
        while (!cancel.IsCancellationRequested && clock.GetElapsedTime(start) < duration)
        {
            var offset = clock.GetElapsedTime(start).TotalSeconds;
            samples.Add(new NetworkProbeSample(offset, probe()));
            var wait = interval - (clock.GetElapsedTime(start) - TimeSpan.FromSeconds(offset));
            if (wait > TimeSpan.Zero)
                cancel.WaitHandle.WaitOne(wait);
        }
        return samples;
    }

    private static double? SinglePing(string host)
    {
        try
        {
            using var ping = new System.Net.NetworkInformation.Ping();
            var reply = ping.Send(host, 1000);
            return reply.Status == System.Net.NetworkInformation.IPStatus.Success ? reply.RoundtripTime : null;
        }
        catch (System.Net.NetworkInformation.PingException)
        {
            return null;
        }
    }

    /// <summary>F37.3: pings while three streams upload to Cloudflare's speed test endpoint (random bytes, nothing personal).</summary>
    public static (PingStats Loaded, double UploadMbps) BufferbloatUpload(PingStats idle)
    {
        var result = Bufferbloat(() => idle, () => Ping("1.1.1.1", 30, 100), UploadLoad, token => token.WaitHandle.WaitOne(1500), TimeSpan.FromSeconds(20));
        return (result.Loaded, result.DownloadMbps);
    }

    internal static async Task UploadLoad(Action<int> count, CancellationToken token)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("NOVAIS-boost/1.0");
        var payload = new byte[2_000_000];
        Random.Shared.NextBytes(payload);
        async Task Stream()
        {
            while (!token.IsCancellationRequested)
            {
                using var content = new ByteArrayContent(payload);
                using var response = await http.PostAsync("https://speed.cloudflare.com/__up", content, token);
                response.EnsureSuccessStatusCode();
                count(payload.Length);
            }
        }
        await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => Stream()));
    }

    private static async Task DownloadLoad(Action<int> count, CancellationToken token)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("NOVAIS-boost/1.0");
        await using var stream = await http.GetStreamAsync("https://speed.cloudflare.com/__down?bytes=500000000", token);
        await ReadLoad(stream, count, token);
    }

    internal static async Task ReadLoad(Stream stream, Action<int> count, CancellationToken token)
    {
        var buffer = new byte[1 << 16];
        int read;
        while ((read = await stream.ReadAsync(buffer, token)) > 0)
            count(read);
    }

    internal static string[] DnsAddresses(NetworkInterface adapter) => adapter.GetIPProperties().DnsAddresses
        .Where(address => address.AddressFamily == AddressFamily.InterNetwork).Select(address => address.ToString()).ToArray();

    public static IReadOnlyList<DnsResult> BenchmarkDns(NetworkInterface? adapter) =>
        BenchmarkDns(adapter is null ? [] : DnsAddresses(adapter), Query);

    internal static IReadOnlyList<DnsResult> BenchmarkDns(IEnumerable<string> current, Func<string, string, double?> query)
    {
        var servers = current.Select(address => (Name: "Atual", Address: address)).ToList();
        servers.AddRange(PublicResolvers.Where(resolver => servers.All(server => server.Address != resolver.Primary))
            .Select(resolver => (resolver.Name, resolver.Primary)));

        var results = new List<DnsResult>();
        foreach (var (name, address) in servers)
        {
            var times = new List<double>();
            var failures = 0;
            foreach (var domain in Domains)
            {
                var elapsed = query(address, domain);
                if (elapsed is { } ms)
                    times.Add(ms);
                else
                    failures++;
            }
            var sorted = times.Order().ToArray();
            results.Add(new DnsResult(name, address, sorted.Length == 0 ? double.PositiveInfinity : sorted[sorted.Length / 2], failures));
        }
        return results.OrderBy(result => result.Failures).ThenBy(result => result.MedianMs).ToArray();
    }

    internal static double? Query(string server, string domain)
    {
        using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { ReceiveTimeout = 1000 };
        var id = (ushort)Random.Shared.Next(1, ushort.MaxValue);
        var query = NetworkAnalysis.BuildQuery(id, domain);
        var buffer = new byte[512];
        var watch = Stopwatch.StartNew();
        try
        {
            socket.SendTo(query, new IPEndPoint(IPAddress.Parse(server), 53));
            var length = socket.Receive(buffer);
            return NetworkAnalysis.IsValidReply(buffer.AsSpan(0, length), id) ? watch.Elapsed.TotalMilliseconds : null;
        }
        catch (SocketException)
        {
            return null;
        }
    }
}

internal interface IWindowsDnsSystem
{
    string? ReadNameServers(Guid adapter);
    int? GetIndex(Guid adapter);
    void Run(string program, params string[] arguments);
}

internal sealed class WindowsDnsSystem : IWindowsDnsSystem
{
    public string? ReadNameServers(Guid adapter)
    {
        using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{adapter:B}");
        return key?.GetValue("NameServer") as string;
    }

    public int? GetIndex(Guid adapter) => NetworkInterface.GetAllNetworkInterfaces()
        .FirstOrDefault(nic => Guid.TryParse(nic.Id, out var id) && id == adapter)?.GetIPProperties().GetIPv4Properties().Index;

    public void Run(string program, params string[] arguments) => WindowsCommand.Run(program, arguments);
}

/// <summary>IPv4 DNS servers per adapter. Reads the registry; writes with netsh (by interface index).</summary>
internal sealed class WindowsDnsSettings(IWindowsDnsSystem system) : IDnsSettings
{
    public WindowsDnsSettings() : this(new WindowsDnsSystem()) { }

    public DnsState Read(DnsAction action)
    {
        var servers = (system.ReadNameServers(action.InterfaceId) ?? "")
            .Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new DnsState(servers);
    }

    public void Write(DnsAction action, DnsState state)
    {
        var index = system.GetIndex(action.InterfaceId)?.ToString(CultureInfo.InvariantCulture)
            ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.8b456cf27d0a4ced", ((object?)(action.Alias) ?? string.Empty)));

        if (state.Servers.Length == 0)
            system.Run("netsh.exe", "interface", "ipv4", "set", "dnsservers", $"name={index}", "source=dhcp");
        else
        {
            system.Run("netsh.exe", "interface", "ipv4", "set", "dnsservers", $"name={index}", "source=static", $"address={state.Servers[0]}", "register=primary", "validate=no");
            for (var position = 1; position < state.Servers.Length; position++)
                system.Run("netsh.exe", "interface", "ipv4", "add", "dnsservers", $"name={index}", $"address={state.Servers[position]}",
                    $"index={position + 1}", "validate=no");
        }
        system.Run("ipconfig.exe", "/flushdns");
    }
}
