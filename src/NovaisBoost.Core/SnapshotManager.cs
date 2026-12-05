using System.Globalization;
using System.Text.Json;

namespace NovaisBoost.Core;

public sealed record SnapshotInfo(string Path, int TweakCount, long RestorePointNumber, bool Pending)
{
    /// <summary>Applied tweak ids, oldest first, without repetition.</summary>
    public IReadOnlyList<string> TweakIds { get; init; } = [];
}

internal sealed record SettingBackup(TweakAction Action, SettingState Before);
internal sealed record TweakBackup(string Id, SettingBackup[] Settings);
internal sealed record SnapshotState(
    int Version, string Owner, long RestorePointNumber, bool Pending, bool Closed, TweakBackup[] Tweaks);
internal sealed record SnapshotFile(string Path, SnapshotState State);

public sealed class SnapshotManager(
    string dataDirectory, string owner, IRestorePointProvider restorePoints, IActionLog log)
{
    private const int Version = 1;
    private readonly string _backupDirectory = Path.Combine(dataDirectory, "backups");
    private readonly Action<Stream, Action<Stream>> _write = (stream, serialize) => serialize(stream);

    internal SnapshotManager(string dataDirectory, string owner, IRestorePointProvider restorePoints, IActionLog log,
        Action<Stream, Action<Stream>> write) : this(dataDirectory, owner, restorePoints, log) => _write = write;

    public SnapshotInfo? GetActive()
    {
        var file = ReadActive();
        return file is null ? null : new SnapshotInfo(
            file.Path, file.State.Tweaks.Length, file.State.RestorePointNumber, file.State.Pending)
        {
            TweakIds = file.State.Tweaks.Select(tweak => tweak.Id).Distinct(StringComparer.Ordinal).ToArray()
        };
    }

    internal IDisposable Acquire()
    {
        Directory.CreateDirectory(dataDirectory);
        try
        {
            return new FileStream(Path.Combine(dataDirectory, "changes.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException error)
        {
            throw new IOException(global::NovaisBoost.Core.Strings.T("legacy.0a4b14051d82d9ac"), error);
        }
    }

    internal SnapshotFile? ReadActive()
    {
        if (!Directory.Exists(_backupDirectory))
            return null;

        SnapshotFile? active = null;
        foreach (var directory in Directory.EnumerateDirectories(_backupDirectory, $"*-{owner}-*"))
        {
            var path = Path.Combine(directory, "state.json");
            if (!File.Exists(path))
                continue;

            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            var state = JsonSerializer.Deserialize<SnapshotState>(file, TweakCatalog.JsonOptions);
            if (state is null || state.Version != Version || state.Owner != owner ||
                state.RestorePointNumber <= 0 || state.Tweaks is not { Length: > 0 } ||
                state.Tweaks.Any(tweak => string.IsNullOrWhiteSpace(tweak.Id) || tweak.Settings is not { Length: > 0 }))
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.4510638d23a2ef02", ((object?)(path) ?? string.Empty)));

            if (state.Closed)
                continue;
            if (active is not null)
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.c05e54ae1a5083ea"));
            active = new SnapshotFile(path, state);
        }
        return active;
    }

    internal RestorePoint EnsureRestorePoint()
    {
        var point = restorePoints.Ensure();
        if (point.SequenceNumber <= 0)
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.b46ec8d599ad59a0"));
        log.Info(point.Reused ? $"Ponto de restauração existente verificado: {point.SequenceNumber}."
            : global::NovaisBoost.Core.Strings.T("legacy.50df131569796797", ((object?)(point.SequenceNumber) ?? string.Empty)));
        return point;
    }

    internal SnapshotFile Begin(SnapshotFile? active, TweakBackup tweak, RestorePoint point)
    {
        var path = active?.Path ?? Path.Combine(_backupDirectory,
            $"{DateTimeOffset.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture)}-{owner}-{Guid.NewGuid():N}", "state.json");
        var tweaks = active is null ? [tweak] : active.State.Tweaks.Append(tweak).ToArray();
        var file = new SnapshotFile(path, new SnapshotState(Version, owner, point.SequenceNumber, true, false, tweaks));
        Save(file);
        return file;
    }

    internal void Save(SnapshotFile file)
    {
        WriteAtomic(file.Path, file.State);
        log.Info($"Backup gravado em {file.Path}.");
    }

    internal void SavePreRevert(SnapshotFile active, SettingBackup[] settings, RestorePoint point)
    {
        var path = Path.Combine(Path.GetDirectoryName(active.Path)!, $"pre-revert-{Guid.NewGuid():N}.json");
        WriteAtomic(path, new SnapshotState(Version, owner, point.SequenceNumber, false, true,
            [new TweakBackup("pre-revert", settings)]));
        log.Info($"Estado anterior à reversão gravado em {path}.");
    }

    private void WriteAtomic<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                _write(stream, output => JsonSerializer.Serialize(output, value, TweakCatalog.JsonOptions));
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }
}
