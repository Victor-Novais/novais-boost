using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class GpuCatalogTests
{
    [Fact]
    public void AllDocumentedPciIdsClassifyExactlyOnce()
    {
        var devices = DataCatalog.Gpus().SelectMany(family => family.DeviceIds.Select(device => (family, device))).ToArray();
        Assert.True(devices.Length >= 200);
        Assert.Equal(devices.Length, devices.DistinctBy(item => (item.family.VendorId, item.device)).Count());
        Assert.Equal(["1002", "10DE", "8086"], devices.Select(item => item.family.VendorId).Distinct().Order(StringComparer.Ordinal));
        foreach (var (family, device) in devices)
        {
            var id = GpuPciId.FromWindowsId($@"PCI\VEN_{family.VendorId}&DEV_{device}&SUBSYS_00000000&REV_A1\3&TEST");
            Assert.NotNull(id);
            var mismatchName = new GpuInfo("Microsoft Basic Display Adapter", null, null, null, null, PciId: id);
            var match = Assert.IsType<GpuModelMatch>(mismatchName.Classification);
            Assert.Equal(family.Family, match.Family);
            Assert.Equal(family.Kind, mismatchName.Kind);
            Assert.Equal(family.Source, match.Source);
        }
    }

    [Theory]
    [InlineData(0x1002, 0x15BF, GpuKind.Integrated, Av1Capability.EncodeDecode, false)]
    [InlineData(0x1002, 0x7420, GpuKind.Discrete, Av1Capability.None, false)]
    [InlineData(0x1002, 0x744C, GpuKind.Discrete, Av1Capability.EncodeDecode, true)]
    [InlineData(0x8086, 0x56A0, GpuKind.Discrete, Av1Capability.EncodeDecode, false)]
    [InlineData(0x8086, 0xE20B, GpuKind.Discrete, Av1Capability.EncodeDecode, true)]
    [InlineData(0x10DE, 0x2786, GpuKind.Discrete, Av1Capability.EncodeDecode, true)]
    [InlineData(0x10DE, 0x1C02, GpuKind.Discrete, Av1Capability.None, false)]
    public void CapabilitiesUseDeviceIdWhenDriverNamesDisagree(
        ushort vendor, ushort device, GpuKind kind, Av1Capability av1, bool hags)
    {
        var gpu = new GpuInfo("Intel(R) UHD Graphics", null, null, null, null, PciId: new(vendor, device));
        Assert.Equal(kind, gpu.Kind);
        Assert.Equal(av1, gpu.Classification?.Av1);
        Assert.Equal(hags, Compatibility.SupportsHags(gpu));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(@"USB\VEN_1002&DEV_15BF")]
    [InlineData(@"PCI\VEN_1002&DEV_15BFA")]
    [InlineData(@"PCI\VEN_1002&DEV_ZZZZ")]
    [InlineData(@"PCI\VEN_FFFF&DEV_15BF")]
    public void MalformedPciIdIsRejected(string? raw) => Assert.Null(GpuPciId.FromWindowsId(raw));

    [Fact]
    public void UnknownDeviceDoesNotInheritCapabilitiesFromItsName()
    {
        var id = GpuPciId.FromWindowsId(@"pci\ven_10de&dev_ffff");
        Assert.Equal(new GpuPciId(0x10DE, 0xFFFF), id);
        var gpu = new GpuInfo("GeForce RTX 4070", null, null, null, null, PciId: id);
        Assert.Equal(GpuVendor.Nvidia, gpu.Vendor);
        Assert.Equal(GpuKind.Unknown, gpu.Kind);
        Assert.False(gpu.IsDiscrete);
        Assert.False(Compatibility.SupportsHags(gpu));
    }

    [Fact]
    public void DuplicateAndInvalidDeviceIdsAreRejected()
    {
        var family = DataCatalog.Gpus()[0];
        Assert.Throws<InvalidDataException>(() => new GpuCatalog([family, family]));
        Assert.Throws<InvalidDataException>(() => new GpuCatalog([family with { DeviceIds = ["xxx"] }]));
        Assert.Throws<InvalidDataException>(() => new GpuCatalog([family with { VendorId = "0x1002" }]));
    }
}
