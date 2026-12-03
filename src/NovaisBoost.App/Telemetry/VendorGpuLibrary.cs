using System.Runtime.InteropServices;

namespace NovaisBoost.App.Telemetry;

internal interface IVendorGpuLibrary : IDisposable
{
    nint Export(string name);
}

internal sealed class VendorGpuLibrary(nint handle) : IVendorGpuLibrary
{
    private nint _handle = handle;
    public static bool DriverPresent(string file) => IsSupportedHost && File.Exists(Path.Combine(Environment.SystemDirectory, file));

    public static IVendorGpuLibrary? Open(string file) =>
        IsSupportedHost && NativeLibrary.TryLoad(file, typeof(VendorGpuLibrary).Assembly, DllImportSearchPath.System32, out var library)
            ? new VendorGpuLibrary(library) : null;

    public nint Export(string name) => NativeLibrary.TryGetExport(_handle, name, out var address) ? address : 0;

    public void Dispose()
    {
        if (_handle != 0)
            NativeLibrary.Free(_handle);
        _handle = 0;
    }

    private static bool IsSupportedHost => OperatingSystem.IsWindows() && RuntimeInformation.ProcessArchitecture == Architecture.X64;
}
