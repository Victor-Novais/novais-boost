using System.ComponentModel;
using NovaisBoost.App;
using NovaisBoost.Core;
using Xunit;

namespace NovaisBoost.App.Tests;

public sealed class RepairAdapterTests
{
    [Fact]
    public void BcdReadsAndChangesOnlyTheCurrentBootEntry()
    {
        var command = new CommandFixture { Output = "useplatformclock    Sim\r\n" };
        var store = new WindowsBcdStore(command);
        Assert.Equal("yes", store.Read("useplatformclock").Value);
        Assert.Equal(["bcdedit.exe /enum {current}"], command.Commands);

        store.Write("useplatformclock", new BcdState("no"));
        store.Write("useplatformclock", new BcdState(null));
        Assert.Equal(["bcdedit.exe /set {current} useplatformclock no", "bcdedit.exe /deletevalue {current} useplatformclock"],
            command.Commands.Skip(1));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BcdHandlesMissingElevationOnlyForAnUnelevatedRead(bool elevated)
    {
        var error = new Win32Exception(5);
        var command = new CommandFixture { CommandError = error, Elevated = elevated };
        var store = new WindowsBcdStore(command);

        if (elevated)
            Assert.Same(error, Assert.Throws<Win32Exception>(() => store.Read("useplatformclock")));
        else
            Assert.Contains(Strings.T("legacy.744833f568b515de"), Assert.Throws<UnauthorizedAccessException>(() => store.Read("useplatformclock")).Message);
    }

    [Theory]
    [InlineData("AUTOTUNINGLEVEL", 3, "normal", "AutoTuningLevelLocal")]
    [InlineData("RSS", 1, "enabled", "ReceiveSideScaling")]
    [InlineData("rss", 0, "disabled", "ReceiveSideScaling")]
    public void TcpReadsRecognizedWmiValuesWithoutRunningNetsh(string key, int value, string expected, string property)
    {
        var command = new CommandFixture { WmiValue = value };
        Assert.Equal(expected, new WindowsTcpSettings(command).Read(key).Value);
        Assert.Contains(property, command.Query, StringComparison.Ordinal);
        Assert.Empty(command.Commands);
    }

    [Fact]
    public void TcpFallsBackOnWmiFailureAndRejectsOutputItCannotRestore()
    {
        var command = new CommandFixture { WmiError = new TimeoutException(), Output = "Receive-Side Scaling State : enabled" };
        var settings = new WindowsTcpSettings(command);
        Assert.Equal("enabled", settings.Read("rss").Value);
        Assert.Equal(["netsh.exe int tcp show global"], command.Commands);

        command.Output = "Receive-Side Scaling State : invalid";
        Assert.Throws<InvalidDataException>(() => settings.Read("rss"));
        Assert.Throws<InvalidDataException>(() => settings.Read("unrecognized"));
        Assert.Throws<InvalidOperationException>(() => settings.Write("rss", new TcpState("desconhecido")));
        Assert.Equal(2, command.Commands.Count);

        settings.Write("RSS", new TcpState("DISABLED"));
        Assert.Equal("netsh.exe int tcp set global rss=disabled", command.Commands[^1]);
    }

    private sealed class CommandFixture : IRepairCommandSystem
    {
        public List<string> Commands { get; } = [];
        public string Output { get; set; } = "";
        public Exception? CommandError { get; init; }
        public Exception? WmiError { get; init; }
        public int? WmiValue { get; init; }
        public string Query { get; private set; } = "";
        public bool Elevated { get; init; }

        public string Run(string executable, params string[] arguments)
        {
            Commands.Add($"{executable} {string.Join(' ', arguments)}");
            return CommandError is null ? Output : throw CommandError;
        }

        public bool IsElevated() => Elevated;

        public int? ReadTcpValue(string query, string property)
        {
            Assert.Contains(property, query, StringComparison.Ordinal);
            Query = query;
            return WmiError is null ? WmiValue : throw WmiError;
        }
    }
}
