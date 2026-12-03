using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class ServiceStartupTests
{
    [Theory]
    [InlineData("Auto", false, ServiceStartup.Automatic, "auto")]
    [InlineData("Auto", true, ServiceStartup.AutomaticDelayed, "delayed-auto")]
    [InlineData("Manual", null, ServiceStartup.Manual, "demand")]
    [InlineData("Disabled", null, ServiceStartup.Disabled, "disabled")]
    public void RecognizedServiceStartupModesRoundTrip(string mode, bool? delayed, ServiceStartup expected, string commandMode)
    {
        var system = new ServiceFixture { State = [(mode, delayed)] };
        var controller = new WindowsServiceController(system);
        Assert.Equal(expected, controller.GetStartup("Example.Service_2"));
        controller.SetStartup("Example.Service_2", expected);
        Assert.Equal(["Example.Service_2"], system.Reads);
        Assert.Equal(("Example.Service_2", commandMode), Assert.Single(system.Writes));
    }

    [Fact]
    public void MissingServiceIsDistinctFromAnUnreadableStartupMode()
    {
        var system = new ServiceFixture();
        var controller = new WindowsServiceController(system);
        Assert.Null(controller.GetStartup("Example"));
        system.State = [("Auto", null)];
        Assert.Throws<InvalidOperationException>(() => controller.GetStartup("Example"));
        Assert.Throws<InvalidDataException>(() => controller.SetStartup("Example", (ServiceStartup)int.MaxValue));
        Assert.Empty(system.Writes);
    }

    [Fact]
    public void InvalidServiceNameNeverReachesWmi()
    {
        var system = new ServiceFixture();
        var controller = new WindowsServiceController(system);
        Assert.Throws<InvalidDataException>(() => controller.GetStartup("invalid' name"));
        Assert.Empty(system.Reads);
    }

    private sealed class ServiceFixture : IServiceStartupSystem
    {
        public List<string> Reads { get; } = [];
        public List<(string Name, string Mode)> Writes { get; } = [];
        public (string? Mode, bool? Delayed)[] State { get; set; } = [];

        public (string? Mode, bool? Delayed)[] ReadStartup(string name)
        {
            Reads.Add(name);
            return State;
        }

        public void SetStartup(string name, string mode) => Writes.Add((name, mode));
    }
}
