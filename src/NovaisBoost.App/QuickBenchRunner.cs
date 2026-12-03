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
        var disk = Disk(temporaryFolder, diskSize, unbuffered, duration);
        return new QuickBenchResult(single, multi, memory, disk.SequentialReadMbps, disk.SequentialWriteMbps,
            disk.RandomReadIops, disk.RandomWriteIops);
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
    private static DiskMeasurements Disk(string folder, long size, bool unbuffered, TimeSpan duration)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"quickbench-{Guid.NewGuid():N}.tmp");
        const int block = 4 << 20;
        const int randomBlock = 4 << 10;
        try
        {
            var data = GC.AllocateUninitializedArray<byte>(block, pinned: true);
            Random.Shared.NextBytes(data);
            var writeOptions = FileOptions.WriteThrough | (unbuffered ? NoBuffering : FileOptions.None);
            var writeWatch = Stopwatch.StartNew();
            using (var write = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 0, writeOptions))
                for (long written = 0; written < size; written += block)
                    write.Write(data);
            var sequentialWrite = size / 1_000_000d / writeWatch.Elapsed.TotalSeconds;

            var watch = Stopwatch.StartNew();
            long read = 0;
            var options = unbuffered ? NoBuffering | FileOptions.SequentialScan : FileOptions.SequentialScan;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None, 0, options))
            {
                int count;
                while ((count = stream.Read(data, 0, block)) > 0)
                    read += count;
            }
            var sequentialRead = read / 1_000_000d / watch.Elapsed.TotalSeconds;

            var random = RandomAccessMeasurements(path, size, randomBlock, unbuffered, duration);
            return new DiskMeasurements(sequentialRead, sequentialWrite, random.ReadIops, random.WriteIops);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static (double ReadIops, double WriteIops) RandomAccessMeasurements(string path, long size, int block, bool unbuffered,
        TimeSpan duration)
    {
        if (size < block)
            return (double.NaN, double.NaN);
        var buffer = GC.AllocateUninitializedArray<byte>(block, pinned: true);
        var options = FileOptions.RandomAccess | (unbuffered ? NoBuffering : FileOptions.None);
        var window = duration < TimeSpan.FromSeconds(2) ? duration : TimeSpan.FromSeconds(2);
        double Measure(FileAccess access, bool write)
        {
            using var stream = new FileStream(path, FileMode.Open, access, FileShare.ReadWrite, 0, options);
            var operations = 0L;
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed < window)
            {
                var offset = Random.Shared.NextInt64(0, size / block) * block;
                stream.Position = offset;
                if (write)
                    stream.Write(buffer, 0, buffer.Length);
                else
                    _ = stream.Read(buffer, 0, buffer.Length);
                operations++;
            }
            return operations / Math.Max(0.001, watch.Elapsed.TotalSeconds);
        }

        return (Measure(FileAccess.Read, false), Measure(FileAccess.ReadWrite, true));
    }

    private sealed record DiskMeasurements(double SequentialReadMbps, double SequentialWriteMbps, double RandomReadIops, double RandomWriteIops);
}
