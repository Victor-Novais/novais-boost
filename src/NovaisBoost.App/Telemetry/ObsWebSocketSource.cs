using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

internal interface IObsWebSocket : IAsyncDisposable
{
    Task ConnectAsync(Uri address, CancellationToken cancellationToken);
    Task SendAsync(string message, CancellationToken cancellationToken);
    Task<string?> ReceiveAsync(CancellationToken cancellationToken);
}

internal sealed class ClientObsWebSocket : IObsWebSocket
{
    private readonly ClientWebSocket _socket = new();

    public Task ConnectAsync(Uri address, CancellationToken cancellationToken) => _socket.ConnectAsync(address, cancellationToken);

    public async Task SendAsync(string message, CancellationToken cancellationToken) =>
        await _socket.SendAsync(Encoding.UTF8.GetBytes(message), WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);

    public async Task<string?> ReceiveAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        using var message = new MemoryStream();
        ValueWebSocketReceiveResult result;
        do
        {
            result = await _socket.ReceiveAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
            if (result.MessageType == WebSocketMessageType.Close)
                return null;
            if (result.MessageType != WebSocketMessageType.Text || message.Length + result.Count > 65_536)
                throw new InvalidDataException("OBS websocket message is not a supported text frame.");
            message.Write(buffer, 0, result.Count);
        } while (!result.EndOfMessage);
        return Encoding.UTF8.GetString(message.GetBuffer(), 0, checked((int)message.Length));
    }

    public async ValueTask DisposeAsync()
    {
        if (_socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
            try { await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "NOVAIS monitor", timeout.Token).ConfigureAwait(false); }
            catch (Exception error) when (error is WebSocketException or OperationCanceledException) { }
        }
        _socket.Dispose();
    }
}

internal static class ObsWebSocketAddress
{
    public static Uri Local(int port) => new($"ws://127.0.0.1:{port}/");

    public static bool IsLocal(Uri address) => address.Scheme == "ws" && address.IsLoopback &&
        address.Port is >= 1 and <= 65535 && address.UserInfo.Length == 0 && address.Query.Length == 0 && address.Fragment.Length == 0;
}

internal static class ObsWebSocketProtocol
{
    public static async Task AuthenticateAsync(IObsWebSocket socket, byte[]? password,
        CancellationToken cancellationToken)
    {
        var hello = await ReceiveObject(socket, cancellationToken).ConfigureAwait(false);
        if (Number(hello.RootElement, "op") != 0)
            throw new InvalidDataException("OBS websocket did not send Hello.");
        var data = hello.RootElement.GetProperty("d");
        var rpcVersion = data.TryGetProperty("rpcVersion", out var version) && version.TryGetInt32(out var parsedVersion)
            ? parsedVersion : 1;
        string? authentication = null;
        if (data.TryGetProperty("authentication", out var auth) && auth.ValueKind == JsonValueKind.Object)
        {
            if (password is null || !auth.TryGetProperty("salt", out var salt) || !auth.TryGetProperty("challenge", out var challenge))
                throw new InvalidDataException("OBS websocket requires a configured local password.");
            authentication = ObsWebSocketAuthentication.Response(password, salt.GetString()!, challenge.GetString()!);
        }

        await socket.SendAsync(JsonSerializer.Serialize(new
        {
            op = 1,
            d = new { rpcVersion, authentication, eventSubscriptions = 0 }
        }), cancellationToken).ConfigureAwait(false);

        using (var identified = await ReceiveUntil(socket, item => Number(item.RootElement, "op") == 2, cancellationToken).ConfigureAwait(false)) { }
    }

    public static async Task<ObsWebSocketStats> GetStatsAsync(IObsWebSocket socket, CancellationToken cancellationToken)
    {
        var requestId = Guid.NewGuid().ToString("N");
        await socket.SendAsync(JsonSerializer.Serialize(new
        {
            op = 6,
            d = new { requestType = "GetStats", requestId, requestData = new { } }
        }), cancellationToken).ConfigureAwait(false);

        using var response = await ReceiveUntil(socket, item => Number(item.RootElement, "op") == 7 &&
            item.RootElement.TryGetProperty("d", out var responseData) && responseData.TryGetProperty("requestId", out var id) &&
            string.Equals(id.GetString(), requestId, StringComparison.Ordinal), cancellationToken).ConfigureAwait(false);
        var result = response.RootElement.GetProperty("d");
        if (!result.GetProperty("requestStatus").GetProperty("result").GetBoolean())
            throw new InvalidDataException("OBS rejected the read-only GetStats request.");
        var stats = result.GetProperty("responseData");
        return new(ReadCounter(stats, "renderSkippedFrames"), ReadCounter(stats, "outputSkippedFrames"));
    }

    public static async Task<ObsStreamStatus> GetStreamStatusAsync(IObsWebSocket socket,
        CancellationToken cancellationToken)
    {
        var requestId = Guid.NewGuid().ToString("N");
        await socket.SendAsync(JsonSerializer.Serialize(new
        {
            op = 6,
            d = new { requestType = "GetStreamStatus", requestId, requestData = new { } }
        }), cancellationToken).ConfigureAwait(false);

        using var response = await ReceiveUntil(socket, item => Number(item.RootElement, "op") == 7 &&
            item.RootElement.TryGetProperty("d", out var responseData) && responseData.TryGetProperty("requestId", out var id) &&
            string.Equals(id.GetString(), requestId, StringComparison.Ordinal), cancellationToken).ConfigureAwait(false);
        var result = response.RootElement.GetProperty("d");
        if (!result.GetProperty("requestStatus").GetProperty("result").GetBoolean())
            throw new InvalidDataException("OBS rejected the read-only GetStreamStatus request.");
        var status = result.GetProperty("responseData");
        var congestion = ReadCounter(status, "outputCongestion");
        if (congestion > 1)
            throw new InvalidDataException("OBS GetStreamStatus returned congestion outside the documented range.");
        return new(DateTimeOffset.UtcNow, ReadBoolean(status, "outputActive"), ReadBoolean(status, "outputReconnecting"),
            congestion, ReadCounter(status, "outputSkippedFrames"),
            ReadCounter(status, "outputTotalFrames"));
    }

    private static async Task<JsonDocument> ReceiveObject(IObsWebSocket socket, CancellationToken cancellationToken)
    {
        var payload = await socket.ReceiveAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new EndOfStreamException("OBS websocket closed before the response completed.");
        return JsonDocument.Parse(payload, new JsonDocumentOptions { MaxDepth = 16 });
    }

    private static async Task<JsonDocument> ReceiveUntil(IObsWebSocket socket, Func<JsonDocument, bool> predicate,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < 32; index++)
        {
            var message = await ReceiveObject(socket, cancellationToken).ConfigureAwait(false);
            if (predicate(message))
                return message;
            message.Dispose();
        }
        throw new InvalidDataException("OBS websocket sent too many unrelated messages.");
    }

    private static int Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.TryGetInt32(out var number) ? number : -1;

    private static bool ReadBoolean(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : throw new InvalidDataException($"OBS GetStreamStatus did not return a valid {property} value.");

    private static double ReadCounter(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value) || !value.TryGetDouble(out var counter) ||
            !double.IsFinite(counter) || counter < 0)
            throw new InvalidDataException($"OBS GetStats did not return a valid {property} counter.");
        return counter;
    }
}

internal static class ObsWebSocketAuthentication
{
    public static string Response(ReadOnlySpan<byte> password, string salt, string challenge)
    {
        var passwordAndSalt = new byte[password.Length + Encoding.UTF8.GetByteCount(salt)];
        password.CopyTo(passwordAndSalt);
        Encoding.UTF8.GetBytes(salt, passwordAndSalt.AsSpan(password.Length));
        var secretHash = SHA256.HashData(passwordAndSalt);
        var secret = Convert.ToBase64String(secretHash);
        var secretAndChallenge = Encoding.UTF8.GetBytes(secret + challenge);
        try { return Convert.ToBase64String(SHA256.HashData(secretAndChallenge)); }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordAndSalt);
            CryptographicOperations.ZeroMemory(secretHash);
            CryptographicOperations.ZeroMemory(secretAndChallenge);
        }
    }
}

internal interface IObsStreamStatusProvider
{
    ObsStreamStatus? LatestStreamStatus { get; }
}

internal sealed class ObsWebSocketSource(bool enabled, int port = 4455, ObsSecretStore? secretStore = null,
    Func<IObsWebSocket>? createSocket = null) : ITelemetrySource, IObsStreamStatusProvider, IDisposable
{
    public static readonly TelemetrySourceDescriptor Description = new("obs-websocket", ["ST-02"],
        new(TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(1)));

    private readonly ObsSecretStore _secrets = secretStore ?? new ObsSecretStore(ObsSecretStore.DefaultPath);
    private readonly Func<IObsWebSocket> _createSocket = createSocket ?? (() => new ClientObsWebSocket());
    private CancellationTokenSource? _cancellation;
    private Task? _poller;
    private byte[]? _password;
    private ObsWebSocketStats? _latest;
    private ObsStreamStatus? _latestStreamStatus;

    public TelemetrySourceDescriptor Descriptor => Description;

    public bool Start()
    {
        Stop();
        if (!enabled || !ObsWebSocketAddress.IsLocal(ObsWebSocketAddress.Local(port)))
            return false;
        try { _password = _secrets.Read(); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or CryptographicException)
        {
            return false;
        }
        _cancellation = new CancellationTokenSource();
        _poller = Task.Run(() => Poll(_cancellation.Token));
        return true;
    }

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp) => ObsWebSocketMetrics.Samples(
        Volatile.Read(ref _latest), timestamp);

    public ObsStreamStatus? LatestStreamStatus => Volatile.Read(ref _latestStreamStatus);

    public void Stop()
    {
        if (_cancellation is null)
            return;
        _cancellation.Cancel();
        try { _poller?.GetAwaiter().GetResult(); }
        catch (OperationCanceledException) { }
        _cancellation.Dispose();
        _cancellation = null;
        _poller = null;
        if (_password is not null)
            CryptographicOperations.ZeroMemory(_password);
        _password = null;
        Volatile.Write(ref _latest, null);
        Volatile.Write(ref _latestStreamStatus, null);
    }

    public void Dispose() => Stop();

    private async Task Poll(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var socket = _createSocket();
                await socket.ConnectAsync(ObsWebSocketAddress.Local(port), cancellationToken).ConfigureAwait(false);
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(3));
                    await ObsWebSocketProtocol.AuthenticateAsync(socket, _password, timeout.Token).ConfigureAwait(false);
                }
                while (!cancellationToken.IsCancellationRequested)
                {
                    using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    timeout.CancelAfter(TimeSpan.FromSeconds(3));
                    var stats = await ObsWebSocketProtocol.GetStatsAsync(socket, timeout.Token).ConfigureAwait(false);
                    Volatile.Write(ref _latest, stats);
                    var streamStatus = await ObsWebSocketProtocol.GetStreamStatusAsync(socket, timeout.Token).ConfigureAwait(false);
                    Volatile.Write(ref _latestStreamStatus, streamStatus);
                    await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return; }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                Volatile.Write(ref _latest, null);
                Volatile.Write(ref _latestStreamStatus, null);
                try { await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken).ConfigureAwait(false); }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return; }
            }
        }
    }
}
