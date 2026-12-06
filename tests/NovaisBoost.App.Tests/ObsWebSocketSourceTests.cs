using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using NovaisBoost.App.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class ObsWebSocketSourceTests
{
    [Fact]
    public async Task FakeObsServerAuthenticatesAndServesReadOnlyStats()
    {
        const string password = "secret that must not appear in logs";
        var passwordBytes = System.Text.Encoding.UTF8.GetBytes(password);
        var expectedResponse = ObsWebSocketAuthentication.Response(passwordBytes, "salt-123", "challenge-456");
        var server = new FakeObsWebSocketServer("salt-123", "challenge-456");

        await server.ConnectAsync(ObsWebSocketAddress.Local(4455), CancellationToken.None);
        await ObsWebSocketProtocol.AuthenticateAsync(server, passwordBytes, CancellationToken.None);
        var stats = await ObsWebSocketProtocol.GetStatsAsync(server, CancellationToken.None);
        var streamStatus = await ObsWebSocketProtocol.GetStreamStatusAsync(server, CancellationToken.None);

        Assert.Equal(expectedResponse, server.Authentication);
        Assert.Equal(new(2, 5), stats);
        Assert.Equal(new[] { "GetStats", "GetStreamStatus" }, server.RequestTypes);
        Assert.True(streamStatus.Active);
        Assert.False(streamStatus.Reconnecting);
        Assert.Equal(0.2, streamStatus.Congestion);
        Assert.Equal(5, streamStatus.SkippedFrames);
        Assert.DoesNotContain(server.ClientMessages, message => message.Contains(password, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ClientWebSocketUsesLocalReadOnlyObsProtocolAndClosesCleanly()
    {
        using var listener = new TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var server = Task.Run(async () =>
        {
            using var connection = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = connection.GetStream();
            var handshake = await ReadHttpHandshakeAsync(stream, timeout.Token);
            var key = handshake.Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
                .Single(line => line.StartsWith("Sec-WebSocket-Key:", StringComparison.OrdinalIgnoreCase))
                .Split(':', 2)[1].Trim();
#pragma warning disable CA5350 // RFC 6455 requires SHA-1 for the WebSocket upgrade accept value.
            var accept = Convert.ToBase64String(SHA1.HashData(Encoding.ASCII.GetBytes(key + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
#pragma warning restore CA5350
            var response = Encoding.ASCII.GetBytes($"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {accept}\r\n\r\n");
            await stream.WriteAsync(response, timeout.Token);

            using var socket = WebSocket.CreateFromStream(stream, true, null, TimeSpan.FromSeconds(5));
            await SendJsonAsync(socket, "{\"op\":0,\"d\":{\"rpcVersion\":1}}", timeout.Token);
            Assert.Equal(1, GetOperation(await ReceiveTextAsync(socket, timeout.Token)));
            await SendJsonAsync(socket, "{\"op\":2,\"d\":{\"negotiatedRpcVersion\":1}}", timeout.Token);
            await ReplyToRequestAsync(socket, "GetStats", "{\"renderSkippedFrames\":2,\"outputSkippedFrames\":5}", timeout.Token);
            await ReplyToRequestAsync(socket, "GetStreamStatus",
                "{\"outputActive\":true,\"outputReconnecting\":false,\"outputCongestion\":0.2,\"outputSkippedFrames\":5,\"outputTotalFrames\":500}", timeout.Token);
            var close = await socket.ReceiveAsync(new byte[256], timeout.Token);
            Assert.Equal(WebSocketMessageType.Close, close.MessageType);
            await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "test complete", timeout.Token);
        }, timeout.Token);

        await using (var client = new ClientObsWebSocket())
        {
            await client.ConnectAsync(ObsWebSocketAddress.Local(port), timeout.Token);
            await ObsWebSocketProtocol.AuthenticateAsync(client, null, timeout.Token);
            Assert.Equal(new(2, 5), await ObsWebSocketProtocol.GetStatsAsync(client, timeout.Token));
            var status = await ObsWebSocketProtocol.GetStreamStatusAsync(client, timeout.Token);
            Assert.True(status.Active);
            Assert.Equal(0.2, status.Congestion);
        }
        await server;
    }

    [Fact]
    public async Task ObsProtocolRequiresPasswordWhenServerAdvertisesAuthentication()
    {
        var server = new FakeObsWebSocketServer("salt", "challenge");
        await server.ConnectAsync(ObsWebSocketAddress.Local(4455), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            ObsWebSocketProtocol.AuthenticateAsync(server, null, CancellationToken.None));
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, -1)]
    public async Task ObsProtocolRejectsFailedStatsAndInvalidCounters(bool success, double frames)
    {
        var server = new FakeObsWebSocketServer("", "", requireAuthentication: false,
            requestSucceeded: success, renderFrames: frames);
        await server.ConnectAsync(ObsWebSocketAddress.Local(4455), CancellationToken.None);
        await ObsWebSocketProtocol.AuthenticateAsync(server, null, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(() => ObsWebSocketProtocol.GetStatsAsync(server, CancellationToken.None));
    }

    [Theory]
    [InlineData(true, 1.5, true)]
    [InlineData(true, 0.2, false)]
    [InlineData(false, 0.2, true)]
    public async Task ObsProtocolRejectsFailedStatusOutOfRangeCongestionAndMissingBooleans(bool requestSucceeded,
        double congestion, bool activePresent)
    {
        var server = new FakeObsWebSocketServer("", "", requireAuthentication: false,
            requestSucceeded: requestSucceeded, congestion: congestion, activePresent: activePresent);
        await server.ConnectAsync(ObsWebSocketAddress.Local(4455), CancellationToken.None);
        await ObsWebSocketProtocol.AuthenticateAsync(server, null, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(() => ObsWebSocketProtocol.GetStreamStatusAsync(server, CancellationToken.None));
    }

    [Fact]
    public void LocalAddressValidationRejectsRemoteHostsAndSchemes()
    {
        Assert.True(ObsWebSocketAddress.IsLocal(ObsWebSocketAddress.Local(4455)));
        Assert.False(ObsWebSocketAddress.IsLocal(new Uri("ws://example.com:4455/")));
        Assert.False(ObsWebSocketAddress.IsLocal(new Uri("wss://127.0.0.1:4455/")));
        Assert.False(ObsWebSocketAddress.IsLocal(new Uri("ws://user@127.0.0.1:4455/")));
    }

    [Fact]
    public void IntegrationIsOffByDefaultAndDoesNotOpenSocket()
    {
        var connected = false;
        using var source = new ObsWebSocketSource(false, createSocket: () =>
        {
            connected = true;
            return new FakeObsWebSocketServer("salt", "challenge");
        });

        Assert.False(source.Start());
        Assert.False(connected);
    }

    [Fact]
    public void DefaultMonitorSourceIsPresentButDisabled()
    {
        var source = Assert.Single(MonitorView.DefaultSources(), item => item.Descriptor.Id == "obs-websocket");

        Assert.False(source.Start());
    }

    [Fact]
    public void EnabledSourcePollsReadOnlyStatsAndStreamStatusThenClearsOnStop()
    {
        using var folder = new TemporaryDirectory();
        var server = new FakeObsWebSocketServer("", "", requireAuthentication: false);
        using var source = new ObsWebSocketSource(true,
            secretStore: new ObsSecretStore(Path.Combine(folder.Path, "obs-secret.dat"), new TestProtector()),
            createSocket: () => server);

        Assert.True(source.Start());
        Assert.True(SpinWait.SpinUntil(() => source.LatestStreamStatus is not null, TimeSpan.FromSeconds(10)));
        Assert.Equal(new[] { "GetStats", "GetStreamStatus" }, server.RequestTypes);
        Assert.Contains(source.Sample(DateTimeOffset.UnixEpoch), sample => sample.MetricId == "ST-02");
        Assert.True(source.LatestStreamStatus!.Active);

        source.Stop();

        Assert.Null(source.LatestStreamStatus);
        Assert.Empty(source.Sample(DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public async Task FailedLocalConnectionClearsStateAndStopsRetryOnCancellation()
    {
        using var folder = new TemporaryDirectory();
        var socket = new FailedConnectWebSocket();
        using var source = new ObsWebSocketSource(true,
            secretStore: new ObsSecretStore(Path.Combine(folder.Path, "obs-secret.dat"), new TestProtector()),
            createSocket: () => socket);

        Assert.True(source.Start());
        Assert.True(SpinWait.SpinUntil(() => socket.Attempted, TimeSpan.FromSeconds(2)));
        await Task.Delay(100);
        source.Stop();

        Assert.Null(source.LatestStreamStatus);
        Assert.Empty(source.Sample(DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void EnabledSourceStaysUnavailableWhenSavedCredentialCannotBeUnprotected()
    {
        using var folder = new TemporaryDirectory();
        var path = Path.Combine(folder.Path, "obs-secret.dat");
        new ObsSecretStore(path, new TestProtector()).Save(Encoding.UTF8.GetBytes("secret"));
        var socketCreated = false;
        using var source = new ObsWebSocketSource(true,
            secretStore: new ObsSecretStore(path, new ThrowingProtector()),
            createSocket: () =>
            {
                socketCreated = true;
                return new FakeObsWebSocketServer("", "", requireAuthentication: false);
            });

        Assert.False(source.Start());
        Assert.False(socketCreated);
        Assert.Empty(source.Sample(DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void EnabledSourceAuthenticatesWithProtectedPasswordAndZeroesItOnStop()
    {
        using var folder = new TemporaryDirectory();
        var password = Encoding.UTF8.GetBytes("local obs password");
        var protector = new TrackingProtector(password.ToArray());
        var store = new ObsSecretStore(Path.Combine(folder.Path, "obs-secret.dat"), protector);
        store.Save(password);
        var server = new FakeObsWebSocketServer("salt", "challenge");
        using var source = new ObsWebSocketSource(true, secretStore: store, createSocket: () => server);

        Assert.True(source.Start());
        Assert.True(SpinWait.SpinUntil(() => source.LatestStreamStatus is not null, TimeSpan.FromSeconds(3)));
        Assert.NotNull(server.Authentication);
        var decryptedPassword = Assert.IsType<byte[]>(protector.DecryptedPassword);

        source.Stop();

        Assert.All(decryptedPassword, value => Assert.Equal(0, value));
        Assert.Null(source.LatestStreamStatus);
    }

    [Fact]
    public async Task ObsProtocolStopsAfterThirtyTwoUnrelatedMessages()
    {
        var server = new FakeObsWebSocketServer("", "", requireAuthentication: false, unrelatedMessages: 32);
        await server.ConnectAsync(ObsWebSocketAddress.Local(4455), CancellationToken.None);
        await ObsWebSocketProtocol.AuthenticateAsync(server, null, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidDataException>(() => ObsWebSocketProtocol.GetStatsAsync(server, CancellationToken.None));
        Assert.Contains("GetStats", server.RequestTypes);
    }

    [Fact]
    public void SecretStoreProtectsBytesAtRestAndCanReadForSameUser()
    {
        using var folder = new TemporaryDirectory();
        var protector = new TestProtector();
        var store = new ObsSecretStore(Path.Combine(folder.Path, "obs-secret.dat"), protector);
        var password = System.Text.Encoding.UTF8.GetBytes("local-obs-secret");

        store.Save(password);
        var persisted = File.ReadAllBytes(Path.Combine(folder.Path, "obs-secret.dat"));
        var restored = store.Read();

        Assert.False(persisted.AsSpan().SequenceEqual(password));
        Assert.Equal(password, restored);
        Assert.Equal(1, protector.ProtectCalls);
        Assert.Equal(1, protector.UnprotectCalls);

        store.Delete();
        Assert.False(File.Exists(Path.Combine(folder.Path, "obs-secret.dat")));
    }

    private sealed class FakeObsWebSocketServer(string salt, string challenge, bool requireAuthentication = true,
        bool requestSucceeded = true, double renderFrames = 2, double congestion = 0.2, bool activePresent = true,
        int unrelatedMessages = 0) : IObsWebSocket
    {
        private readonly Channel<string> _toClient = Channel.CreateUnbounded<string>();
        public List<string> ClientMessages { get; } = [];
        public List<string> RequestTypes { get; } = [];
        public string? Authentication { get; private set; }

        public Task ConnectAsync(Uri address, CancellationToken cancellationToken)
        {
            Assert.True(ObsWebSocketAddress.IsLocal(address));
            object? authentication = requireAuthentication ? new { salt, challenge } : null;
            _toClient.Writer.TryWrite(JsonSerializer.Serialize(new
            {
                op = 0,
                d = new { rpcVersion = 1, authentication }
            }));
            return Task.CompletedTask;
        }

        public Task SendAsync(string message, CancellationToken cancellationToken)
        {
            ClientMessages.Add(message);
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;
            var op = root.GetProperty("op").GetInt32();
            if (op == 1)
            {
                Authentication = root.GetProperty("d").GetProperty("authentication").GetString();
                _toClient.Writer.TryWrite("{\"op\":2,\"d\":{\"negotiatedRpcVersion\":1}}");
            }
            else if (op == 6)
            {
                var data = root.GetProperty("d");
                var requestId = data.GetProperty("requestId").GetString();
                var requestType = data.GetProperty("requestType").GetString()!;
                RequestTypes.Add(requestType);
                for (var index = 0; index < unrelatedMessages; index++)
                    _toClient.Writer.TryWrite("{\"op\":5,\"d\":{}}");
                object responseData = requestType == "GetStats"
                    ? new { renderSkippedFrames = renderFrames, outputSkippedFrames = 5 }
                    : new { outputActive = activePresent ? (bool?)true : null, outputReconnecting = (bool?)false,
                        outputCongestion = congestion, outputSkippedFrames = 5, outputTotalFrames = 500 };
                _toClient.Writer.TryWrite(JsonSerializer.Serialize(new
                {
                    op = 7,
                    d = new
                    {
                        requestId,
                        requestStatus = new { result = requestSucceeded, code = requestSucceeded ? 100 : 400 },
                        responseData
                    }
                }));
            }
            else
                throw new InvalidDataException("Unexpected OBS websocket operation.");
            return Task.CompletedTask;
        }

        public async Task<string?> ReceiveAsync(CancellationToken cancellationToken) =>
            await _toClient.Reader.ReadAsync(cancellationToken);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private static async Task<string> ReadHttpHandshakeAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var bytes = new List<byte>();
        while (!bytes.TakeLast(4).SequenceEqual("\r\n\r\n"u8.ToArray()))
        {
            var one = new byte[1];
            var count = await stream.ReadAsync(one, cancellationToken);
            if (count == 0)
                throw new EndOfStreamException("WebSocket handshake ended before headers completed.");
            bytes.Add(one[0]);
        }
        return Encoding.ASCII.GetString(bytes.ToArray());
    }

    private static async Task SendJsonAsync(WebSocket socket, string json, CancellationToken cancellationToken) =>
        await socket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, cancellationToken);

    private static async Task<string> ReceiveTextAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var bytes = new byte[4096];
        var result = await socket.ReceiveAsync(bytes, cancellationToken);
        return Encoding.UTF8.GetString(bytes, 0, result.Count);
    }

    private static int GetOperation(string message)
    {
        using var document = JsonDocument.Parse(message);
        return document.RootElement.GetProperty("op").GetInt32();
    }

    private static async Task ReplyToRequestAsync(WebSocket socket, string expectedType, string responseData,
        CancellationToken cancellationToken)
    {
        var request = await ReceiveTextAsync(socket, cancellationToken);
        using var document = JsonDocument.Parse(request);
        var data = document.RootElement.GetProperty("d");
        Assert.Equal(expectedType, data.GetProperty("requestType").GetString());
        var requestId = data.GetProperty("requestId").GetString();
        var response = $"{{\"op\":7,\"d\":{{\"requestId\":\"{requestId}\",\"requestStatus\":{{\"result\":true,\"code\":100}},\"responseData\":{responseData}}}}}";
        await SendJsonAsync(socket, response, cancellationToken);
    }

    private sealed class FailedConnectWebSocket : IObsWebSocket
    {
        private int _attempted;
        public bool Attempted => Volatile.Read(ref _attempted) != 0;
        public Task ConnectAsync(Uri address, CancellationToken cancellationToken)
        {
            Interlocked.Exchange(ref _attempted, 1);
            throw new InvalidDataException("fixture connection failure");
        }
        public Task SendAsync(string message, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> ReceiveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class TestProtector : IUserDataProtector
    {
        public int ProtectCalls { get; private set; }
        public int UnprotectCalls { get; private set; }
        public byte[] Protect(ReadOnlySpan<byte> data)
        {
            ProtectCalls++;
            return data.ToArray().Select(value => (byte)(value ^ 0x5a)).ToArray();
        }
        public byte[] Unprotect(ReadOnlySpan<byte> data)
        {
            UnprotectCalls++;
            return data.ToArray().Select(value => (byte)(value ^ 0x5a)).ToArray();
        }
    }

    private sealed class ThrowingProtector : IUserDataProtector
    {
        public byte[] Protect(ReadOnlySpan<byte> data) => data.ToArray();
        public byte[] Unprotect(ReadOnlySpan<byte> data) => throw new CryptographicException("fixture failure");
    }

    private sealed class TrackingProtector(byte[] decryptedPassword) : IUserDataProtector
    {
        public byte[]? DecryptedPassword { get; private set; }
        public byte[] Protect(ReadOnlySpan<byte> data) => data.ToArray();
        public byte[] Unprotect(ReadOnlySpan<byte> data) => DecryptedPassword = decryptedPassword;
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "novais-obs-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, recursive: true);
        }
    }
}
