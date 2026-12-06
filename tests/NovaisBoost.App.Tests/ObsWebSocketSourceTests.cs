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

    private sealed class FakeObsWebSocketServer(string salt, string challenge) : IObsWebSocket
    {
        private readonly Channel<string> _toClient = Channel.CreateUnbounded<string>();
        public List<string> ClientMessages { get; } = [];
        public List<string> RequestTypes { get; } = [];
        public string? Authentication { get; private set; }

        public Task ConnectAsync(Uri address, CancellationToken cancellationToken)
        {
            Assert.True(ObsWebSocketAddress.IsLocal(address));
            _toClient.Writer.TryWrite(JsonSerializer.Serialize(new
            {
                op = 0,
                d = new { rpcVersion = 1, authentication = new { salt, challenge } }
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
                object responseData = requestType == "GetStats"
                    ? new { renderSkippedFrames = 2, outputSkippedFrames = 5 }
                    : new { outputActive = true, outputReconnecting = false, outputCongestion = 0.2, outputSkippedFrames = 5, outputTotalFrames = 500 };
                _toClient.Writer.TryWrite(JsonSerializer.Serialize(new
                {
                    op = 7,
                    d = new
                    {
                        requestId,
                        requestStatus = new { result = true, code = 100 },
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
