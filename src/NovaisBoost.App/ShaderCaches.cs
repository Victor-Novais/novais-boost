using System.Security.Cryptography;
using System.Text;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record ShaderCacheFileInfo(string RelativePath, long Bytes, DateTime LastWriteUtc);

internal interface IShaderCacheFileSystem
{
    bool DirectoryExists(string path);
    bool IsReparsePoint(string path);
    bool IsDirectoryEmpty(string path);
    IReadOnlyList<string> EnumerateDirectories(string path);
    IReadOnlyList<ShaderCacheFileInfo> EnumerateFiles(string path);
    void CreateDirectory(string path);
    void MoveDirectory(string source, string destination);
    void DeleteDirectory(string path);
}

internal sealed class PhysicalShaderCacheFileSystem : IShaderCacheFileSystem
{
    public bool DirectoryExists(string path) => Directory.Exists(path);

    public bool IsReparsePoint(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;

    public bool IsDirectoryEmpty(string path) => !Directory.EnumerateFileSystemEntries(path).Any();

    public IReadOnlyList<string> EnumerateDirectories(string path)
    {
        EnsurePlainDirectory(path);
        var result = new List<string>();
        foreach (var entry in Directory.EnumerateFileSystemEntries(path))
        {
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException(Strings.T("shaderCache.reparsePoint", entry));
            if ((attributes & FileAttributes.Directory) != 0)
                result.Add(entry);
        }
        return result;
    }

    public IReadOnlyList<ShaderCacheFileInfo> EnumerateFiles(string path)
    {
        EnsurePlainDirectory(path);
        var result = new List<ShaderCacheFileInfo>();
        Visit(path, path, result);
        return result;
    }

    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    public void MoveDirectory(string source, string destination) => Directory.Move(source, destination);

    public void DeleteDirectory(string path) => Directory.Delete(path, recursive: false);

    private static void EnsurePlainDirectory(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException(Strings.T("shaderCache.reparsePoint", path));
    }

    private static void Visit(string root, string directory, ICollection<ShaderCacheFileInfo> result)
    {
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException(Strings.T("shaderCache.reparsePoint", entry));
            if ((attributes & FileAttributes.Directory) != 0)
            {
                Visit(root, entry, result);
                continue;
            }

            var file = new FileInfo(entry);
            result.Add(new(Path.GetRelativePath(root, entry), file.Length, file.LastWriteTimeUtc));
        }
    }
}

/// <summary>Reads only conventional cache folders beneath the signed-in user's LocalAppData directory.</summary>
internal sealed class WindowsShaderCaches : IShaderCaches
{
    private readonly string _localAppData;
    private readonly string _backupRoot;
    private readonly IShaderCacheFileSystem _fileSystem;

    public WindowsShaderCaches(string localAppData, IShaderCacheFileSystem? fileSystem = null)
    {
        _localAppData = Path.GetFullPath(localAppData);
        _backupRoot = Path.Combine(_localAppData, "NOVAIS boost", "backups", "shader-cache");
        _fileSystem = fileSystem ?? new PhysicalShaderCacheFileSystem();
    }

    public ShaderCacheState Read(ShaderCacheAction action)
    {
        var directories = Candidates().Where(candidate => _fileSystem.DirectoryExists(candidate.Path))
            .Select(candidate =>
            {
                ValidatePlainPath(candidate.Path);
                return Describe(candidate.Path);
            }).ToArray();
        var backupExists = _fileSystem.DirectoryExists(_backupRoot);
        if (backupExists)
            ValidateBackupAncestors();
        var backupPresent = backupExists && !_fileSystem.IsDirectoryEmpty(_backupRoot);
        return new(directories, backupPresent);
    }

    public void Write(ShaderCacheAction action, ShaderCacheState state)
    {
        var candidates = Candidates();
        if (state.BackupPresent)
        {
            BackUp(candidates);
            return;
        }

        Restore(candidates, state);
    }

    private ShaderCacheDirectoryState Describe(string path)
    {
        var files = _fileSystem.EnumerateFiles(path);
        return files.Count == 0
            ? new(path, 0, 0, DateTime.MinValue, DateTime.MinValue)
            : new(path, files.Count, files.Sum(file => file.Bytes), files.Min(file => file.LastWriteUtc), files.Max(file => file.LastWriteUtc));
    }

    private void BackUp(IReadOnlyList<(string Name, string Path)> candidates)
    {
        ValidateBackupAncestors();
        if (_fileSystem.DirectoryExists(_backupRoot))
            throw new InvalidOperationException(Strings.T("shaderCache.backupAlreadyExists", _backupRoot));

        var found = candidates.Where(candidate => _fileSystem.DirectoryExists(candidate.Path)).ToArray();
        if (found.Length == 0)
            return;

        _fileSystem.CreateDirectory(_backupRoot);
        foreach (var candidate in found)
        {
            ValidatePlainPath(candidate.Path);
            _ = _fileSystem.EnumerateFiles(candidate.Path); // Reject reparse points before moving a tree.
            _fileSystem.MoveDirectory(candidate.Path, BackupPath(candidate));
        }
    }

    private void Restore(IReadOnlyList<(string Name, string Path)> candidates, ShaderCacheState expected)
    {
        ValidateBackupAncestors();
        foreach (var candidate in candidates)
            ValidatePlainPath(candidate.Path);

        var expectedPaths = expected.Directories.Select(directory => Path.GetFullPath(directory.Path))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (expectedPaths.Any(path => candidates.All(candidate => !Path.GetFullPath(candidate.Path).Equals(path, StringComparison.OrdinalIgnoreCase))))
            throw new InvalidDataException(Strings.T("shaderCache.unknownBackupPath"));

        if (!_fileSystem.DirectoryExists(_backupRoot))
        {
            if (expectedPaths.Any(path => !_fileSystem.DirectoryExists(path)))
                throw new InvalidOperationException(Strings.T("shaderCache.backupMissing", _backupRoot));
            return;
        }

        if (_fileSystem.IsReparsePoint(_backupRoot))
            throw new IOException(Strings.T("shaderCache.reparsePoint", _backupRoot));

        var backedUp = _fileSystem.EnumerateDirectories(_backupRoot).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in candidates)
        {
            var backup = BackupPath(candidate);
            if (!backedUp.Contains(backup))
                continue;
            if (_fileSystem.DirectoryExists(candidate.Path) && !_fileSystem.IsDirectoryEmpty(candidate.Path))
                throw new InvalidOperationException(Strings.T("shaderCache.restoreConflict", candidate.Path, backup));
        }

        foreach (var expectedPath in expectedPaths)
        {
            var candidate = candidates.Single(item => Path.GetFullPath(item.Path).Equals(expectedPath, StringComparison.OrdinalIgnoreCase));
            if (!_fileSystem.DirectoryExists(BackupPath(candidate)) && !_fileSystem.DirectoryExists(candidate.Path))
                throw new InvalidOperationException(Strings.T("shaderCache.backupMissing", BackupPath(candidate)));
        }

        foreach (var candidate in candidates)
        {
            var backup = BackupPath(candidate);
            if (!backedUp.Contains(backup))
                continue;
            if (_fileSystem.DirectoryExists(candidate.Path))
                _fileSystem.DeleteDirectory(candidate.Path);
            _fileSystem.MoveDirectory(backup, candidate.Path);
        }

        if (_fileSystem.IsDirectoryEmpty(_backupRoot))
            _fileSystem.DeleteDirectory(_backupRoot);
        else
            throw new InvalidDataException(Strings.T("shaderCache.unknownBackupPath"));
    }

    private IReadOnlyList<(string Name, string Path)> Candidates() =>
    [
        ("windows-directx", Path.Combine(_localAppData, "D3DSCache")),
        ("nvidia-dx", Path.Combine(_localAppData, "NVIDIA", "DXCache")),
        ("nvidia-gl", Path.Combine(_localAppData, "NVIDIA", "GLCache")),
        ("nvidia-legacy", Path.Combine(_localAppData, "NVIDIA Corporation", "NV_Cache")),
        ("nvidia-temp-legacy", Path.Combine(_localAppData, "Temp", "NVIDIA Corporation", "NV_Cache")),
        ("amd-dx", Path.Combine(_localAppData, "AMD", "DxCache")),
        ("amd-gl", Path.Combine(_localAppData, "AMD", "GLCache"))
    ];

    private string BackupPath((string Name, string Path) candidate)
    {
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(candidate.Path.ToUpperInvariant())))[..16];
        return Path.Combine(_backupRoot, $"{candidate.Name}-{digest}");
    }

    private void ValidateBackupAncestors()
    {
        var current = _localAppData;
        foreach (var segment in new[] { "NOVAIS boost", "backups", "shader-cache" })
        {
            if (_fileSystem.DirectoryExists(current) && _fileSystem.IsReparsePoint(current))
                throw new IOException(Strings.T("shaderCache.reparsePoint", current));
            current = Path.Combine(current, segment);
        }
        if (_fileSystem.DirectoryExists(current) && _fileSystem.IsReparsePoint(current))
            throw new IOException(Strings.T("shaderCache.reparsePoint", current));
    }

    private void ValidatePlainPath(string path)
    {
        var relative = Path.GetRelativePath(_localAppData, Path.GetFullPath(path));
        if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            throw new InvalidDataException(Strings.T("shaderCache.unknownBackupPath"));

        var current = _localAppData;
        if (_fileSystem.DirectoryExists(current) && _fileSystem.IsReparsePoint(current))
            throw new IOException(Strings.T("shaderCache.reparsePoint", current));
        foreach (var segment in relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);
            if (_fileSystem.DirectoryExists(current) && _fileSystem.IsReparsePoint(current))
                throw new IOException(Strings.T("shaderCache.reparsePoint", current));
        }
    }
}
