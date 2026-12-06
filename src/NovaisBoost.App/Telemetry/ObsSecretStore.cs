using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace NovaisBoost.App.Telemetry;

internal interface IUserDataProtector
{
    byte[] Protect(ReadOnlySpan<byte> data);
    byte[] Unprotect(ReadOnlySpan<byte> data);
}

/// <summary>Windows DPAPI CurrentUser protection. LocalMachine scope is deliberately never requested.</summary>
internal sealed class DpapiCurrentUserProtector : IUserDataProtector
{
    public byte[] Protect(ReadOnlySpan<byte> data) => Transform(data, protect: true);
    public byte[] Unprotect(ReadOnlySpan<byte> data) => Transform(data, protect: false);

    private static byte[] Transform(ReadOnlySpan<byte> data, bool protect)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("OBS credentials require Windows DPAPI CurrentUser.");

        var inputBytes = data.ToArray();
        var inputPointer = Marshal.AllocHGlobal(inputBytes.Length);
        try
        {
            Marshal.Copy(inputBytes, 0, inputPointer, inputBytes.Length);
            var input = new DataBlob(inputBytes.Length, inputPointer);
            DataBlob output;
            var succeeded = protect
                ? CryptProtectData(ref input, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out output)
                : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0, out output);
            if (!succeeded)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not access the OBS credential protected for this Windows user.");
            try
            {
                var result = new byte[output.Length];
                Marshal.Copy(output.Data, result, 0, result.Length);
                return result;
            }
            finally
            {
                _ = LocalFree(output.Data);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(inputBytes);
            Marshal.FreeHGlobal(inputPointer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct DataBlob(int length, IntPtr data)
    {
        public readonly int Length = length;
        public readonly IntPtr Data = data;
    }

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptProtectData(ref DataBlob input, string? description, IntPtr optionalEntropy,
        IntPtr reserved, IntPtr prompt, uint flags, out DataBlob output);

    [DllImport("crypt32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptUnprotectData(ref DataBlob input, IntPtr description, IntPtr optionalEntropy,
        IntPtr reserved, IntPtr prompt, uint flags, out DataBlob output);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);
}

internal sealed class ObsSecretStore(string path, IUserDataProtector? protector = null)
{
    private readonly IUserDataProtector _protector = protector ?? new DpapiCurrentUserProtector();

    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NOVAIS boost", "obs-secret.dat");

    public void Save(ReadOnlySpan<byte> password)
    {
        if (password.IsEmpty)
            throw new ArgumentException("OBS password cannot be empty.", nameof(password));
        var protectedData = _protector.Protect(password);
        var temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllBytes(temporary, protectedData);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(protectedData);
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    public byte[]? Read()
    {
        if (!File.Exists(path))
            return null;
        var protectedData = File.ReadAllBytes(path);
        try { return _protector.Unprotect(protectedData); }
        finally { CryptographicOperations.ZeroMemory(protectedData); }
    }

    public void Delete()
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}
