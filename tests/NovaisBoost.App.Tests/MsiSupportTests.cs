using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class MsiSupportTests
{
    [Fact]
    public void MsiMapperKeepsSupportFlagUnknownSeparateAndIgnoresNonPciClasses()
    {
        (string? Id, string Name, string? Class)[] devices =
        [
            ("PCI\\GPU", "GPU", "Display"),
            ("PCI\\NIC", "NIC", "Net"),
            ("PCI\\USB", "Controller", "USB"),
            ("USB\\MOUSE", "Mouse", "Mouse")
        ];

        var result = WindowsHardwareProbe.MapMsiSupport(devices, id => id switch
        {
            "PCI\\GPU" => true,
            "PCI\\NIC" => false,
            _ => null
        });

        Assert.Equal(3, result.Count);
        Assert.True(result.Single(item => item.Name == "GPU").Supported);
        Assert.False(result.Single(item => item.Name == "NIC").Supported);
        Assert.Null(result.Single(item => item.Name == "Controller").Supported);
    }
}
