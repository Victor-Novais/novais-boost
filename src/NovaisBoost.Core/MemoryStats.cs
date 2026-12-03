namespace NovaisBoost.Core;

public readonly record struct MemoryStats(long FreeBytes, long StandbyBytes)
{
    public static MemoryStats From(ulong zeroPages, ulong freePages, ReadOnlySpan<ulong> standbyPages, ulong pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfZero(pageSize);
        checked
        {
            ulong standby = 0;
            foreach (var pages in standbyPages)
                standby += pages;
            return new((long)((zeroPages + freePages) * pageSize), (long)(standby * pageSize));
        }
    }
}
