using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>23.6: about 30 seconds of CPU, memory and disk measurements. Read-only except for one temporary file.</summary>
internal static class QuickBenchRunner
{
    private const FileOptions NoBuffering = (FileOptions)0x20000000; // FILE_FLAG_NO_BUFFERING: read from the disk, not the cache

    public static QuickBenchResult Run(string temporaryFolder) =>
        Run(temporaryFolder, TimeSpan.FromSeconds(4), Environment.ProcessorCount, 512L << 20, 1L << 30, unbuffered: true);

    internal static QuickBenchResult Run(string temporaryFolder, TimeSpan duration, int processors, long memorySize, long diskSize, bool unbuffered)
    {
        var single = Cpu(1, duration);
        var multi = Cpu(processors, duration);
        var memory = Memory(duration, memorySize);
        var disk = Disk(temporaryFolder, diskSize, unbuffered);
        return new QuickBenchResult(single, multi, memory, disk);
    }

    /// <summary>SHA-256 throughput in MB/s with this many threads.</summary>
    private static double Cpu(int threads, TimeSpan duration)
    {
        long bytes = 0;
        var deadline = Stopwatch.StartNew();
        Parallel.For(0, threads, new ParallelOptions { MaxDegreeOfParallelism = threads }, _ =>
        {
            var buffer = new byte[1 << 20];
            Random.Shared.NextBytes(buffer);
            Span<byte> hash = stackalloc byte[32];
            while (deadline.Elapsed < duration)
            {
                SHA256.HashData(buffer, hash);
                Interlocked.Add(ref bytes, buffer.Length);
            }
        });
        return bytes / 1_000_000d / deadline.Elapsed.TotalSeconds;
    }

    /// <summary>Copy bandwidth (read + write) of a 512 MB buffer, in MB/s.</summary>
    private static unsafe double Memory(TimeSpan duration, long size)
    {
        var source = System.Runtime.InteropServices.NativeMemory.AlignedAlloc((nuint)size, 4096);
        var target = System.Runtime.InteropServices.NativeMemory.AlignedAlloc((nuint)size, 4096);
        try
        {
            System.Runtime.InteropServices.NativeMemory.Fill(source, (nuint)size, 1);
            System.Runtime.InteropServices.NativeMemory.Fill(target, (nuint)size, 0);
            long copied = 0;
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed < duration)
            {
                Buffer.MemoryCopy(source, target, size, size);
                copied += size * 2;
            }
            return copied / 1_000_000d / watch.Elapsed.TotalSeconds;
        }
        finally
        {
            System.Runtime.InteropServices.NativeMemory.AlignedFree(source);
            System.Runtime.InteropServices.NativeMemory.AlignedFree(target);
        }
    }

    /// <summary>Writes a temporary file, then reads it back bypassing the file cache. The file is always deleted.</summary>
    private static double Disk(string folder, long size, bool unbuffered)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"quickbench-{Guid.NewGuid():N}.tmp");
        const int block = 4 << 20;
        try
        {
            var data = GC.AllocateUninitializedArray<byte>(block, pinned: true);
            Random.Shared.NextBytes(data);
            using (var write = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 0, FileOptions.WriteThrough))
                for (long written = 0; written < size; written += block)
                    write.Write(data);

            var watch = Stopwatch.StartNew();
            long read = 0;
            var options = unbuffered ? NoBuffering | FileOptions.SequentialScan : FileOptions.SequentialScan;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None, 0, options))
            {
                int count;
                while ((count = stream.Read(data, 0, block)) > 0)
                    read += count;
            }
            return read / 1_000_000d / watch.Elapsed.TotalSeconds;
        }
        finally
        {
            File.Delete(path);
        }
    }
}
