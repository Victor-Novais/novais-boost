using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class VirtualMachineDetectorTests
{
    [Theory]
    [InlineData("Microsoft Corporation", "Virtual Machine")]
    [InlineData("Microsoft Corporation", "Windows Sandbox")]
    [InlineData("VMware, Inc.", "VMware Virtual Platform")]
    [InlineData("Oracle Corporation", "VirtualBox")]
    [InlineData("innotek GmbH", "VirtualBox")]
    public void RecognizesSupportedVirtualMachineSignatures(string manufacturer, string model) =>
        Assert.True(VirtualMachineDetector.IsSupported(manufacturer, model));

    [Theory]
    [InlineData("Dell Inc.", "XPS 8960")]
    [InlineData("Dell Inc.", "VMware appliance")]
    [InlineData("ASUSTeK COMPUTER INC.", "Hyper-V compatible motherboard")]
    [InlineData("Microsoft Corporation", "Surface Laptop")]
    [InlineData(null, "Virtual Machine")]
    [InlineData("VMware, Inc.", null)]
    public void RejectsPhysicalOrIncompleteHostSignatures(string? manufacturer, string? model) =>
        Assert.False(VirtualMachineDetector.IsSupported(manufacturer, model));
}
