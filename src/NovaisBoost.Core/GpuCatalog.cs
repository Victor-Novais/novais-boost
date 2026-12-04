using System.Globalization;
using System.Text.RegularExpressions;

namespace NovaisBoost.Core;

public enum GpuKind { Unknown, Integrated, Discrete }

public enum Av1Capability { Unknown, None, Decode, EncodeDecode }

public readonly partial record struct GpuPciId(ushort VendorId, ushort DeviceId)
{
    public GpuVendor Vendor() => VendorId switch
    {
        0x10DE => GpuVendor.Nvidia,
        0x1002 => GpuVendor.Amd,
        0x8086 => GpuVendor.Intel,
        _ => GpuVendor.Other
    };

    public static GpuPciId? FromWindowsId(string? id)
    {
        var match = HardwareId().Match(id ?? "");
        if (!match.Success || !TryHex(match.Groups[1].ValueSpan, out var vendor)
            || !TryHex(match.Groups[2].ValueSpan, out var device) || vendor is 0 or ushort.MaxValue)
            return null;
        return new(vendor, device);
    }

    public override string ToString() => $"{VendorId:X4}:{DeviceId:X4}";

    internal static bool TryHex(ReadOnlySpan<char> value, out ushort result) =>
        ushort.TryParse(value, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out result) && value.Length == 4;

    [GeneratedRegex(@"^PCI\\VEN_([0-9A-F]{4})&DEV_([0-9A-F]{4})(?:[&\\]|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HardwareId();
}

public sealed record GpuFamily(
    string VendorId, string Family, GpuKind Kind, bool? Hags, bool? ResizableBar,
    Av1Capability Av1, Uri Source, IReadOnlyList<string> DeviceIds);

public sealed record GpuModelMatch(
    string Family, GpuKind Kind, bool? Hags, bool? ResizableBar, Av1Capability Av1, Uri Source);

public sealed class GpuCatalog
{
    private static readonly Lazy<GpuCatalog> Catalog = new(() => new GpuCatalog(DataCatalog.Gpus()));
    public static GpuCatalog Embedded => Catalog.Value;

    private readonly Dictionary<GpuPciId, GpuModelMatch> _byId = [];

    public GpuCatalog(IEnumerable<GpuFamily> families)
    {
        foreach (var family in families)
        {
            if (!GpuPciId.TryHex(family.VendorId, out var vendor) || vendor is 0 or ushort.MaxValue
                || string.IsNullOrWhiteSpace(family.Family) || family.Kind == GpuKind.Unknown
                || family.DeviceIds is not { Count: > 0 } || family.Source is not { IsAbsoluteUri: true, Scheme: "https" })
                throw new InvalidDataException("GPU family metadata is incomplete.");
            var classification = new GpuModelMatch(family.Family, family.Kind, family.Hags, family.ResizableBar, family.Av1, family.Source);
            foreach (var raw in family.DeviceIds)
            {
                if (!GpuPciId.TryHex(raw, out var device) || !_byId.TryAdd(new GpuPciId(vendor, device), classification))
                    throw new InvalidDataException($"Invalid or duplicate PCI ID: {family.VendorId}:{raw}.");
            }
        }
    }

    public GpuModelMatch? Match(GpuPciId? id) => id is { } value ? _byId.GetValueOrDefault(value) : null;
}
