using System.Buffers.Binary;
using System.Runtime.InteropServices;
using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class WifiReaderTests
{
    [Fact]
    public void ReaderReturnsOnlyConnectedAdaptersAndDecodesNativeReadings()
    {
        using var api = new WifiFixture();
        var reader = new WindowsWifiReader(api, api);
        Assert.Equal(api.Adapter, Assert.Single(reader.ConnectedAdapters()));
        Assert.Equal([1, 2, 3], reader.CurrentConnection(api.Adapter));
        Assert.Equal(-61, reader.Rssi(api.Adapter));
        Assert.Equal(36, reader.Channel(api.Adapter));
        Assert.Equal(new byte[] { 8, 0, 0, 0, 0, 0, 0, 0 }, reader.BssList(api.Adapter));
        Assert.Equal(5, api.Closed);
        Assert.Equal(4, api.Freed);
    }

    [Theory]
    [InlineData(2, 7)]
    [InlineData(65537, 4194305)]
    public void InvalidSizesNeverReadBeyondTheBuffer(int size, int bssLength)
    {
        using var api = new WifiFixture { QuerySize = size, BssLength = bssLength, Channel = 1000 };
        var reader = new WindowsWifiReader(api, api);
        Assert.Null(reader.Rssi(api.Adapter));
        Assert.Null(reader.Channel(api.Adapter));
        Assert.Null(reader.BssList(api.Adapter));
        Assert.Equal(3, api.Closed);
        Assert.Equal(3, api.Freed);
    }

    [Fact]
    public void UnexpectedChannelNumberIsReportedAsUnavailable()
    {
        using var api = new WifiFixture { Channel = 1000 };
        var reader = new WindowsWifiReader(api, api);
        Assert.Null(reader.Channel(api.Adapter));
        Assert.Equal(1, api.Freed);
    }

    [Fact]
    public void InitializationOrQueryErrorsLeaveTheReaderUnavailable()
    {
        using var api = new WifiFixture { FailOpen = true };
        var reader = new WindowsWifiReader(api, api);
        Assert.Empty(reader.ConnectedAdapters());
        Assert.Null(reader.CurrentConnection(api.Adapter));
        Assert.Null(reader.BssList(api.Adapter));
        Assert.Equal(0, api.Closed);

        api.FailOpen = false;
        api.Error = 5;
        Assert.Null(reader.CurrentConnection(api.Adapter));
        Assert.Null(reader.BssList(api.Adapter));
        Assert.Equal(2, api.Closed);
        Assert.Equal(0, api.Freed);
    }

    private sealed class WifiFixture : IWifiDriver, IWifiReadBuffers, IDisposable
    {
        private readonly HashSet<nint> _memory = [];
        public Guid Adapter { get; } = Guid.NewGuid();
        public bool FailOpen { get; set; }
        public int Error { get; set; }
        public int? QuerySize { get; init; }
        public int BssLength { get; init; } = 8;
        public int Channel { get; init; } = 36;
        public int Closed { get; private set; }
        public int Freed { get; private set; }

        public bool TryOpen(out nint handle)
        {
            handle = FailOpen ? 0 : 1;
            return !FailOpen;
        }

        public byte[] ReadInterfaces(nint handle)
        {
            var data = new byte[WifiScan.ListHeaderSize + 2 * WifiScan.ItemSize];
            BinaryPrimitives.WriteInt32LittleEndian(data, 2);
            Adapter.TryWriteBytes(data.AsSpan(WifiScan.ListHeaderSize, 16));
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(WifiScan.ListHeaderSize + WifiScan.StateOffset), 1);
            return data;
        }

        public void Close(nint handle) => Closed++;

        public int SetBackgroundScan(nint handle, Guid adapter, bool enabled) => throw new NotSupportedException();

        public int Query(nint handle, Guid adapter, int opcode, out int size, out nint data)
        {
            Assert.Equal(Adapter, adapter);
            var bytes = opcode switch
            {
                7 => new byte[] { 1, 2, 3 },
                8 => BitConverter.GetBytes(Channel),
                0x10000102 => BitConverter.GetBytes(-61),
                _ => throw new ArgumentOutOfRangeException(nameof(opcode))
            };
            size = QuerySize ?? bytes.Length;
            data = Error == 0 ? Allocate(bytes) : 0;
            return Error;
        }

        public int GetBssList(nint handle, Guid adapter, out nint data)
        {
            Assert.Equal(Adapter, adapter);
            var bytes = new byte[8];
            BinaryPrimitives.WriteInt32LittleEndian(bytes, BssLength);
            data = Error == 0 ? Allocate(bytes) : 0;
            return Error;
        }

        private nint Allocate(byte[] bytes)
        {
            var address = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, address, bytes.Length);
            _memory.Add(address);
            return address;
        }

        public void Free(nint data)
        {
            Assert.True(_memory.Remove(data));
            Marshal.FreeHGlobal(data);
            Freed++;
        }

        public void Dispose()
        {
            foreach (var address in _memory)
                Marshal.FreeHGlobal(address);
        }
    }
}
