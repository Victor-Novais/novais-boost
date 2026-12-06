using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal interface IWasapiAudioProvider
{
    AudioEndpointFormat? ReadDefault(AudioEndpointRole role);
}

internal sealed class WasapiAudioDiagnostics(IWasapiAudioProvider provider)
{
    public AudioFormatReport Read() => new(Read(AudioEndpointRole.Render), Read(AudioEndpointRole.Capture));

    private AudioEndpointFormat? Read(AudioEndpointRole role)
    {
        try
        {
            return provider.ReadDefault(role);
        }
        catch (Exception error) when (error is COMException or InvalidOperationException or UnauthorizedAccessException or
            PlatformNotSupportedException)
        {
            return null;
        }
    }
}

/// <summary>Read-only WASAPI reader. It queries the default mix format and periods without initializing or starting a stream.</summary>
internal sealed class WindowsWasapiAudioProvider : IWasapiAudioProvider
{
    public static readonly WindowsWasapiAudioProvider Instance = new();
    private const uint ClassContextAll = 23;

    private WindowsWasapiAudioProvider() { }

    public AudioEndpointFormat? ReadDefault(AudioEndpointRole role)
    {
        if (!OperatingSystem.IsWindows())
            return null;

        IMMDeviceEnumerator? enumerator = null;
        IMMDevice? endpoint = null;
        IAudioClient? client = null;
        IntPtr waveFormatPointer = IntPtr.Zero;
        try
        {
            object? enumeratorObject = Activator.CreateInstance<MMDeviceEnumeratorClass>();
            enumerator = enumeratorObject as IMMDeviceEnumerator;
            if (enumerator is null || enumerator.GetDefaultAudioEndpoint(role == AudioEndpointRole.Render ? 0 : 1, 0, out endpoint) < 0 || endpoint is null)
                return null;

            var interfaceId = typeof(IAudioClient).GUID;
            if (endpoint.Activate(ref interfaceId, ClassContextAll, IntPtr.Zero, out client) < 0 || client is null ||
                client.GetMixFormat(out waveFormatPointer) < 0 || waveFormatPointer == IntPtr.Zero ||
                client.GetDevicePeriod(out var defaultPeriod, out var minimumPeriod) < 0)
                return null;

            var format = Marshal.PtrToStructure<WaveFormatEx>(waveFormatPointer);
            if (format.SamplesPerSecond is 0 or > 768_000 || format.Channels is 0 or > 64)
                return null;
            var validBits = format.FormatTag == 0xFFFE && format.ExtraSize >= 22
                ? Marshal.ReadInt16(waveFormatPointer, Marshal.SizeOf<WaveFormatEx>())
                : 0;
            var formatName = format.FormatTag switch
            {
                0x0001 => "PCM",
                0x0003 => "IEEE_FLOAT",
                0xFFFE => "EXTENSIBLE",
                _ => $"WAVEFORMAT_0x{format.FormatTag:X4}"
            };
            return new AudioEndpointFormat(role, (int)format.SamplesPerSecond, format.Channels, format.BitsPerSample,
                validBits > 0 ? validBits : null, formatName, PeriodMilliseconds(defaultPeriod), PeriodMilliseconds(minimumPeriod));
        }
        catch (Exception error) when (error is COMException or InvalidCastException or InvalidOperationException or
            UnauthorizedAccessException or ArgumentException)
        {
            return null;
        }
        finally
        {
            if (waveFormatPointer != IntPtr.Zero)
                Marshal.FreeCoTaskMem(waveFormatPointer);
            Release(client);
            Release(endpoint);
            Release(enumerator);
        }
    }

    private static double? PeriodMilliseconds(long referenceTime) => referenceTime >= 0
        ? referenceTime / 10_000d : null;

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
            Marshal.ReleaseComObject(value);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormatEx
    {
        public ushort FormatTag;
        public ushort Channels;
        public uint SamplesPerSecond;
        public uint AverageBytesPerSecond;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort ExtraSize;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), ClassInterface(ClassInterfaceType.None)]
    private sealed class MMDeviceEnumeratorClass { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(int dataFlow, uint stateMask, out IntPtr devices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig]
        int Activate(ref Guid interfaceId, uint classContext, IntPtr activationParameters,
            [MarshalAs(UnmanagedType.Interface)] out IAudioClient audioClient);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioClient
    {
        [PreserveSig]
        int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);

        [PreserveSig]
        int GetBufferSize(out uint bufferSize);

        [PreserveSig]
        int GetStreamLatency(out long latency);

        [PreserveSig]
        int GetCurrentPadding(out uint padding);

        [PreserveSig]
        int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closestMatch);

        [PreserveSig]
        int GetMixFormat(out IntPtr deviceFormat);

        [PreserveSig]
        int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
    }
}
