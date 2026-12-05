using NovaisBoost.App;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class ShaderCacheTests
{
    private const string LocalAppData = @"C:\Users\test\AppData\Local";
    private static readonly ShaderCacheAction Action = new();

    [Fact]
    public void CacheFoldersMoveIntoBackupAndRestoreWithFilesIntact()
    {
        var fileSystem = new MemoryFileSystem();
        var source = Path.Combine(LocalAppData, "D3DSCache");
        fileSystem.Add(source, [new("one.bin", 12, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc)),
            new("nested/two.bin", 30, new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc))]);
        var caches = new WindowsShaderCaches(LocalAppData, fileSystem);
        var before = caches.Read(Action);

        caches.Write(Action, new ShaderCacheState([], true));

        Assert.Empty(caches.Read(Action).Directories);
        Assert.True(caches.Read(Action).BackupPresent);
        caches.Write(Action, before);
        Assert.True(before.Matches(caches.Read(Action)));
        Assert.Equal(2, fileSystem.Files(source).Count);
    }

    [Fact]
    public void RestoreKeepsBackupWhenDriverHasCreatedNewCacheFiles()
    {
        var fileSystem = new MemoryFileSystem();
        var source = Path.Combine(LocalAppData, "NVIDIA", "DXCache");
        fileSystem.Add(source, [new("original.bin", 20, new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc))]);
        var caches = new WindowsShaderCaches(LocalAppData, fileSystem);
        var before = caches.Read(Action);
        caches.Write(Action, new ShaderCacheState([], true));
        fileSystem.Add(source, [new("regenerated.bin", 7, new DateTime(2026, 1, 4, 0, 0, 0, DateTimeKind.Utc))]);

        Assert.Throws<InvalidOperationException>(() => caches.Write(Action, before));
        Assert.Single(fileSystem.Files(source));
        Assert.True(caches.Read(Action).BackupPresent);
    }

    [Fact]
    public void CacheMetricReportsSizeAndOldestFileAgeWithoutChangingTheCache()
    {
        var date = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
        var state = new ShaderCacheState([new("D3DSCache", 2, 42, date, date.AddDays(1))], false);
        var caches = new FakeCaches(state);
        var source = new ShaderCacheSource(caches);
        var timestamp = new DateTimeOffset(2026, 1, 5, 0, 0, 0, TimeSpan.Zero);

        Assert.True(source.Start());
        var sample = Assert.Single(source.Sample(timestamp));

        Assert.Equal("SH-02", sample.MetricId);
        Assert.Contains("42", sample.Text, StringComparison.Ordinal);
        Assert.Contains("3", sample.Text, StringComparison.Ordinal);
        Assert.Equal(MetricCollectors.Published["shader-cache"], ShaderCacheSource.Description.MetricIds);
        Assert.Equal(0, caches.Writes);
    }

    [Fact]
    public void CacheFolderReparsePointsAreRejectedBeforeBackup()
    {
        var fileSystem = new MemoryFileSystem();
        var source = Path.Combine(LocalAppData, "AMD", "DxCache");
        fileSystem.Add(source, [new("one.bin", 12, DateTime.UtcNow)]);
        fileSystem.ReparsePoints.Add(Path.Combine(LocalAppData, "AMD"));
        var caches = new WindowsShaderCaches(LocalAppData, fileSystem);

        Assert.Throws<IOException>(() => caches.Read(Action));
        Assert.Throws<IOException>(() => caches.Write(Action, new ShaderCacheState([], true)));
        Assert.Single(fileSystem.Files(source));
    }

    private sealed class FakeCaches(ShaderCacheState state) : IShaderCaches
    {
        public int Writes { get; private set; }
        public ShaderCacheState Read(ShaderCacheAction action) => state;
        public void Write(ShaderCacheAction action, ShaderCacheState updated) => Writes++;
    }

    private sealed class MemoryFileSystem : IShaderCacheFileSystem
    {
        private readonly Dictionary<string, List<ShaderCacheFileInfo>> _directories = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> ReparsePoints { get; } = new(StringComparer.OrdinalIgnoreCase);

        public void Add(string path, IReadOnlyList<ShaderCacheFileInfo> files) => _directories[Path.GetFullPath(path)] = [.. files];
        public List<ShaderCacheFileInfo> Files(string path) => _directories[Path.GetFullPath(path)];
        public bool DirectoryExists(string path)
        {
            var fullPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
            var prefix = fullPath + Path.DirectorySeparatorChar;
            return _directories.Keys.Any(candidate => candidate.Equals(fullPath, StringComparison.OrdinalIgnoreCase) ||
                candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }
        public bool IsReparsePoint(string path) => ReparsePoints.Contains(Path.GetFullPath(path));

        public bool IsDirectoryEmpty(string path)
        {
            var fullPath = Path.GetFullPath(path);
            if (_directories.TryGetValue(fullPath, out var files) && files.Count > 0)
                return false;
            var prefix = fullPath.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return !_directories.Keys.Any(candidate => candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        public IReadOnlyList<string> EnumerateDirectories(string path)
        {
            var root = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return _directories.Keys.Where(candidate => candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase) &&
                candidate[root.Length..].IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]) < 0).ToArray();
        }

        public IReadOnlyList<ShaderCacheFileInfo> EnumerateFiles(string path) => Files(path);

        public void CreateDirectory(string path) => _directories.TryAdd(Path.GetFullPath(path), []);

        public void MoveDirectory(string source, string destination)
        {
            var sourcePath = Path.GetFullPath(source);
            var destinationPath = Path.GetFullPath(destination);
            if (!_directories.Remove(sourcePath, out var files) || !_directories.TryAdd(destinationPath, files))
                throw new IOException("Could not move directory.");
        }

        public void DeleteDirectory(string path)
        {
            if (!_directories.Remove(Path.GetFullPath(path)))
                throw new DirectoryNotFoundException(path);
        }
    }
}
