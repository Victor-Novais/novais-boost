using System.Buffers.Binary;
using System.Text;

namespace NovaisBoost.Core;

/// <summary>Memory Device (type 17) structures in the Windows RawSMBIOSData buffer.</summary>
public static class SmbiosMemory
{
    public static IReadOnlyList<MemoryModule> Parse(ReadOnlySpan<byte> raw)
    {
        const int headerLength = 8;
        if (raw.Length < headerLength || BinaryPrimitives.ReadUInt32LittleEndian(raw[4..]) > raw.Length - headerLength)
            return [];

        var table = raw.Slice(headerLength, (int)BinaryPrimitives.ReadUInt32LittleEndian(raw[4..]));
        var modules = new List<MemoryModule>();
        while (table.Length >= 4 && table[0] != 127)
        {
            var length = table[1];
            if (length < 4 || length > table.Length)
                return [];
            var end = table[length..].IndexOf("\0\0"u8);
            if (end < 0)
                return [];
            if (table[0] == 17 && length >= 0x15 && ReadModule(table[..length], table.Slice(length, end)) is { } module)
                modules.Add(module);
            table = table[(length + end + 2)..];
        }
        return modules;
    }

    public static MemoryKind KindOf(int code) => code switch
    {
        24 or 29 => MemoryKind.Ddr3,
        26 or 30 => MemoryKind.Ddr4,
        34 or 35 => MemoryKind.Ddr5,
        _ => MemoryKind.Unknown
    };

    private static MemoryModule? ReadModule(ReadOnlySpan<byte> data, ReadOnlySpan<byte> strings)
    {
        var size = ReadWord(data, 0x0C);
        if (size == 0)
            return null; // Unpopulated socket.
        long capacity = size switch
        {
            0xFFFF => 0, // Installed, size unknown.
            0x7FFF => (long)(ReadDword(data, 0x1C) & 0x7FFFFFFF) << 20,
            _ when (size & 0x8000) != 0 => (long)(size & 0x7FFF) << 10,
            _ => (long)size << 20
        };
        return new MemoryModule(ReadString(strings, data, 0x10) ?? "?", capacity,
            ReadSpeed(data, 0x15, 0x54), ReadSpeed(data, 0x20, 0x58), KindOf(data[0x12]),
            ReadString(strings, data, 0x17), ReadString(strings, data, 0x1A), ReadString(strings, data, 0x11))
        {
            Ranks = data.Length > 0x1B && (data[0x1B] & 0x0F) is var ranks and > 0 ? ranks : null
        };
    }

    private static int ReadSpeed(ReadOnlySpan<byte> data, int offset, int extendedOffset)
    {
        var speed = ReadWord(data, offset);
        return speed == 0xFFFF ? (int)(ReadDword(data, extendedOffset) & 0x7FFFFFFF) : speed;
    }

    private static ushort ReadWord(ReadOnlySpan<byte> data, int offset) =>
        offset + sizeof(ushort) <= data.Length ? BinaryPrimitives.ReadUInt16LittleEndian(data[offset..]) : (ushort)0;

    private static uint ReadDword(ReadOnlySpan<byte> data, int offset) =>
        offset + sizeof(uint) <= data.Length ? BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]) : 0;

    private static string? ReadString(ReadOnlySpan<byte> strings, ReadOnlySpan<byte> data, int offset)
    {
        if (offset >= data.Length || data[offset] == 0)
            return null;
        for (var index = 1; !strings.IsEmpty; index++)
        {
            var end = strings.IndexOf((byte)0);
            if (index == data[offset])
                return Encoding.UTF8.GetString(end < 0 ? strings : strings[..end]).Trim();
            if (end < 0)
                break;
            strings = strings[(end + 1)..];
        }
        return null;
    }
}
