using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class StunMappingTests
{
    [Fact]
    public async Task StunMappingUsesAValidatedLoopbackResponseWithoutContactingAPublicServer()
    {
        using var server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        var port = ((IPEndPoint)server.Client.LocalEndPoint!).Port;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var responder = Task.Run(async () =>
        {
            var request = await server.ReceiveAsync(timeout.Token);
            var response = BuildXorMappedResponse(request.Buffer.AsSpan(8, 12), IPAddress.Parse("198.51.100.34"), 54321);
            await server.SendAsync(response, request.RemoteEndPoint, timeout.Token);
        }, timeout.Token);

        var result = NetworkTools.StunMapping("127.0.0.1", port, TimeSpan.FromSeconds(5));
        await responder;

        Assert.Equal("198.51.100.34", result?.Address);
        Assert.Equal(54321, result?.Port);
    }

    [Theory]
    [InlineData("", 3478, 100)]
    [InlineData("localhost", 0, 100)]
    [InlineData("localhost", 70000, 100)]
    [InlineData("localhost", 3478, 0)]
    public void StunMappingRejectsInvalidRequestParameters(string host, int port, int timeoutMilliseconds) =>
        Assert.Null(NetworkTools.StunMapping(host, port, TimeSpan.FromMilliseconds(timeoutMilliseconds)));

    [Fact]
    public void StunMappingReturnsUnavailableWhenTheLocalPeerDoesNotRespond()
    {
        int port;
        using (var reserve = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            port = ((IPEndPoint)reserve.Client.LocalEndPoint!).Port;

        Assert.Null(NetworkTools.StunMapping("127.0.0.1", port, TimeSpan.FromMilliseconds(100)));
    }

    private static byte[] BuildXorMappedResponse(ReadOnlySpan<byte> transactionId, IPAddress address, int port)
    {
        var response = new byte[32];
        BinaryPrimitives.WriteUInt16BigEndian(response, 0x0101);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(2), 12);
        BinaryPrimitives.WriteUInt32BigEndian(response.AsSpan(4), 0x2112A442);
        transactionId.CopyTo(response.AsSpan(8, 12));
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(20), 0x0020);
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(22), 8);
        response[25] = 0x01;
        BinaryPrimitives.WriteUInt16BigEndian(response.AsSpan(26), (ushort)(port ^ 0x2112));
        var bytes = address.GetAddressBytes();
        for (var index = 0; index < bytes.Length; index++)
            response[28 + index] = (byte)(bytes[index] ^ ((0x2112A442u >> (24 - index * 8)) & 0xff));
        return response;
    }
}
