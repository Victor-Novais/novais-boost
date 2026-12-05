using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;
using Microsoft.Win32;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal interface IRegistryKeyAccess : IDisposable
{
    int ValueCount { get; }
    int SubKeyCount { get; }
    IRegistryKeyAccess? Open(string path, bool writable = false);
    IRegistryKeyAccess? Create(string path);
    void DeleteChild(string path);
    void DeleteValue(string name);
    void SetValue(string name, object data, RegistryValueKind kind);
    int SetNative(string name, NativeRegistryValue value);
    int Query(string name, out uint type, byte[]? data, ref int length);
}

/// <param name="userSid">When set (boot protection running as SYSTEM), "HKCU" means HKEY_USERS\&lt;sid&gt; of the backup owner.</param>
internal sealed class WindowsRegistry(string? userSid = null, Func<RegistryHiveName, IRegistryKeyAccess>? open = null) : IRegistry
{
    public RegistryState Read(RegistryAction action)
    {
        using var root = OpenHive(action.Hive);
        using var key = root.Open(action.Path);
        if (key is null)
            return new RegistryState(false, null, null, CountMissingSegments(root, action.Path));
        var native = ReadValue(key, action.ValueName);
        if (native is null)
            return new RegistryState(true, null);

        return new RegistryState(true, DescribeValue(native, action), native);
    }

    public void Write(RegistryAction action, RegistryState state)
    {
        using var root = OpenHive(action.Hive);
        if (action.OnlyIfValueMissing)
        {
            using var key = root.Open(action.Path, writable: true);
            if (key is null)
                return;
            var current = ReadValue(key, action.ValueName);
            if (state.Value is { } value && current is null)
            {
                var (data, kind) = ToNative(value);
                key.SetValue(action.ValueName, data, kind);
            }
            else if (state.Value is null && current is not null && action.Expected?.Matches(DescribeValue(current, action)) == true)
                key.DeleteValue(action.ValueName);
            return;
        }
        if (state.KeyExists)
        {
            // Creates every missing key in the path (policy keys usually do not exist yet).
            using var key = root.Create(action.Path)
                ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.22bcab30323f2d8c", ((object?)(action.Path) ?? string.Empty)));
            if (state.Value is null)
                key.DeleteValue(action.ValueName);
            else if (state.Native is { } native)
                CheckRegistryResult(key.SetNative(action.ValueName, native));
            else
            {
                var (data, kind) = ToNative(state.Value);
                key.SetValue(action.ValueName, data, kind);
            }
            return;
        }

        using (var key = root.Open(action.Path, writable: true))
        {
            if (key is null)
                return;
            key.DeleteValue(action.ValueName);
            if (key.ValueCount > 0 || key.SubKeyCount > 0)
                return;
        }

        // Remove the keys created by the tweak, from the leaf upwards, stopping at the first one in use.
        var parts = action.Path.Split('\\');
        for (var removed = 0; removed < Math.Max(1, state.MissingSegments) && parts.Length - removed > 1; removed++)
        {
            var path = string.Join('\\', parts[..(parts.Length - removed)]);
            using (var key = root.Open(path))
            {
                if (key is null)
                    continue;
                if (key.ValueCount > 0 || key.SubKeyCount > 0)
                    break;
            }
            root.DeleteChild(path);
        }
    }

    private static int CountMissingSegments(IRegistryKeyAccess root, string path)
    {
        var parts = path.Split('\\');
        var missing = 1;
        while (missing < parts.Length)
        {
            using var ancestor = root.Open(string.Join('\\', parts[..(parts.Length - missing)]));
            if (ancestor is not null)
                break;
            missing++;
        }
        return missing;
    }

    private static NativeRegistryValue? ReadValue(IRegistryKeyAccess key, string name)
    {
        const int fileNotFound = 2;
        const int moreData = 234;
        var length = 0;
        var result = key.Query(name, out _, null, ref length);
        if (result == fileNotFound)
            return null;
        CheckRegistryResult(result);

        for (var attempt = 0; attempt < 3; attempt++)
        {
            // Supply a nonempty buffer even for zero-length values to distinguish a read from a size query.
            var data = new byte[Math.Max(length, 1)];
            length = data.Length;
            result = key.Query(name, out var type, data, ref length);
            if (result == fileNotFound)
                return null;
            if (result == moreData)
                continue;
            CheckRegistryResult(result);
            return new NativeRegistryValue(type, length == data.Length ? data : data[..length]);
        }

        throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.80907a21eeea5289"));
    }

    private static RegistryValue DescribeValue(NativeRegistryValue native, RegistryAction action) => native.Type switch
    {
        0 => ByteArray(RegistryValueType.None, native.Data),
        1 => RegistryValue.From(RegistryValueType.String, RegistryText(native.Data)),
        2 => RegistryValue.From(RegistryValueType.ExpandString, RegistryText(native.Data)),
        3 => ByteArray(RegistryValueType.Binary, native.Data),
        4 when native.Data.Length == 4 => RegistryValue.From(RegistryValueType.Dword, BinaryPrimitives.ReadInt32LittleEndian(native.Data)),
        7 => RegistryValue.From(RegistryValueType.MultiString, RegistryText(native.Data).Split('\0', StringSplitOptions.RemoveEmptyEntries)),
        11 when native.Data.Length == 8 => RegistryValue.From(RegistryValueType.Qword, BinaryPrimitives.ReadInt64LittleEndian(native.Data)),
        _ => throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.4e93bf320348ba84", ((object?)(action.Path) ?? string.Empty), ((object?)(action.ValueName) ?? string.Empty)))
    };

    private static string RegistryText(byte[] data) => Encoding.Unicode.GetString(data).TrimEnd('\0');

    private static RegistryValue ByteArray(RegistryValueType kind, byte[] bytes) =>
        RegistryValue.From(kind, Array.ConvertAll(bytes, value => (int)value));

    private static void CheckRegistryResult(int result)
    {
        if (result != 0)
            throw new Win32Exception(result, global::NovaisBoost.Core.Strings.T("legacy.93891a504372d7c2", ((object?)(result) ?? string.Empty)));
    }

    [DllImport("advapi32.dll", EntryPoint = "RegQueryValueExW", ExactSpelling = true, CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int RegQueryValueEx(
        SafeRegistryHandle key, string name, IntPtr reserved, out uint type, [Out] byte[]? data, ref int length);

    [DllImport("advapi32.dll", EntryPoint = "RegSetValueExW", ExactSpelling = true, CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int RegSetValueEx(
        SafeRegistryHandle key, string name, int reserved, uint type, byte[] data, int length);

    private IRegistryKeyAccess OpenHive(RegistryHiveName hive)
    {
        if (open is not null)
            return open(hive);
        if (hive == RegistryHiveName.CurrentUser && userSid is not null)
        {
            using var users = RegistryKey.OpenBaseKey(RegistryHive.Users, RegistryView.Registry64);
            var key = users.OpenSubKey(userSid, writable: true)
                ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.9a67d66a7048e6c8"));
            return new InteropKey(key);
        }
        return new InteropKey(RegistryKey.OpenBaseKey(hive switch
        {
            RegistryHiveName.CurrentUser => RegistryHive.CurrentUser,
            RegistryHiveName.LocalMachine => RegistryHive.LocalMachine,
            _ => throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.0f67f54f587bac94"))
        }, RegistryView.Registry64));
    }

    private sealed class InteropKey(RegistryKey key) : IRegistryKeyAccess
    {
        public int ValueCount => key.ValueCount;
        public int SubKeyCount => key.SubKeyCount;
        public IRegistryKeyAccess? Open(string path, bool writable = false) =>
            key.OpenSubKey(path, writable) is { } child ? new InteropKey(child) : null;
        public IRegistryKeyAccess? Create(string path) => key.CreateSubKey(path, writable: true) is { } child ? new InteropKey(child) : null;
        public void DeleteChild(string path) => key.DeleteSubKey(path, throwOnMissingSubKey: false);
        public void DeleteValue(string name) => key.DeleteValue(name, throwOnMissingValue: false);
        public void SetValue(string name, object data, RegistryValueKind kind) => key.SetValue(name, data, kind);
        public int SetNative(string name, NativeRegistryValue value) =>
            RegSetValueEx(key.Handle, name, 0, value.Type, value.Data, value.Data.Length);
        public int Query(string name, out uint type, byte[]? data, ref int length) =>
            RegQueryValueEx(key.Handle, name, IntPtr.Zero, out type, data, ref length);
        public void Dispose() => key.Dispose();
    }

    private static (object Data, RegistryValueKind Kind) ToNative(RegistryValue value) => value.Kind switch
    {
        RegistryValueType.String => (value.Value.GetString()!, RegistryValueKind.String),
        RegistryValueType.ExpandString => (value.Value.GetString()!, RegistryValueKind.ExpandString),
        RegistryValueType.Dword => (value.Value.GetInt32(), RegistryValueKind.DWord),
        RegistryValueType.Qword => (value.Value.GetInt64(), RegistryValueKind.QWord),
        RegistryValueType.MultiString => (value.Value.EnumerateArray().Select(text => text.GetString()!).ToArray(), RegistryValueKind.MultiString),
        RegistryValueType.Binary => (value.Value.EnumerateArray().Select(number => number.GetByte()).ToArray(), RegistryValueKind.Binary),
        RegistryValueType.None => (value.Value.EnumerateArray().Select(number => number.GetByte()).ToArray(), RegistryValueKind.None),
        _ => throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.83b9df9c9143a706"))
    };
}

internal interface IServiceStartupSystem
{
    (string? Mode, bool? Delayed)[] ReadStartup(string name);
    void SetStartup(string name, string mode);
}

internal sealed class WindowsServiceStartupSystem : IServiceStartupSystem
{
    public static readonly WindowsServiceStartupSystem Instance = new();
    private WindowsServiceStartupSystem() { }

    public (string? Mode, bool? Delayed)[] ReadStartup(string name) =>
        Wmi.Query($"SELECT StartMode, DelayedAutoStart FROM Win32_Service WHERE Name = '{name}'", item =>
            (item["StartMode"] as string, item["DelayedAutoStart"] as bool?));

    public void SetStartup(string name, string mode) => WindowsCommand.Run("sc.exe", "config", name, "start=", mode);
}

internal sealed class WindowsServiceController(IServiceStartupSystem system) : IServiceController
{
    public ServiceStartup? GetStartup(string name)
    {
        if (!Regex.IsMatch(name, @"\A[a-zA-Z0-9_.-]+\z"))
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.ed27336a67730d98"));

        var rows = system.ReadStartup(name);
        if (rows.Length == 0)
            return null;
        return rows.Single() switch
        {
            ("Auto", true) => ServiceStartup.AutomaticDelayed,
            ("Auto", false) => ServiceStartup.Automatic,
            ("Manual", _) => ServiceStartup.Manual,
            ("Disabled", _) => ServiceStartup.Disabled,
            _ => throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.620ecad8bb028c2a", ((object?)(name) ?? string.Empty)))
        };
    }

    public void SetStartup(string name, ServiceStartup startup)
    {
        var mode = startup switch
        {
            ServiceStartup.Automatic => "auto",
            ServiceStartup.AutomaticDelayed => "delayed-auto",
            ServiceStartup.Manual => "demand",
            ServiceStartup.Disabled => "disabled",
            _ => throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.9050797d5d056864"))
        };
        system.SetStartup(name, mode);
    }
}

internal sealed class WindowsPowerConfig : IPowerConfig
{
    public Guid GetActiveScheme()
    {
        var output = WindowsCommand.Run("powercfg.exe", "/getactivescheme");
        var match = Regex.Match(output, @"\b[0-9a-fA-F]{8}(?:-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}\b");
        return Guid.TryParseExact(match.Value, "D", out var scheme) ? scheme
            : throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.64049d579f8d0652"));
    }

    public void SetActiveScheme(Guid scheme) => WindowsCommand.Run("powercfg.exe", "/setactive", scheme.ToString("D"));
}

internal static class WindowsCommand
{
    public static string Run(string executable, params string[] arguments) => Run(TimeSpan.FromSeconds(15), executable, arguments);

    public static string Run(TimeSpan timeout, string executable, params string[] arguments)
    {
        var info = new ProcessStartInfo(Path.IsPathRooted(executable) ? executable : Path.Combine(Environment.SystemDirectory, executable))
        {
            UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
        };
        foreach (var argument in arguments)
            info.ArgumentList.Add(argument);

        using var process = Process.Start(info) ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.3fc99f5ac0dffab6", ((object?)(executable) ?? string.Empty)));
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(timeout))
        {
            if (!process.HasExited)
                process.Kill();
            throw new TimeoutException(global::NovaisBoost.Core.Strings.T("legacy.a8dd00022ec8497f", ((object?)(executable) ?? string.Empty)));
        }

        Task.WhenAll(output, error).GetAwaiter().GetResult();
        if (process.ExitCode != 0)
            throw new Win32Exception(process.ExitCode, global::NovaisBoost.Core.Strings.T("legacy.65159e6a0e456cd0", ((object?)(executable) ?? string.Empty), ((object?)(process.ExitCode) ?? string.Empty)));
        return output.Result;
    }
}
