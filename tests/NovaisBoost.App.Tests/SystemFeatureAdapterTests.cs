using System.ComponentModel;
using NovaisBoost.App;
using NovaisBoost.Core;
using Xunit;

namespace NovaisBoost.App.Tests;

public sealed class SystemFeatureAdapterTests
{
    [WindowsFact]
    public void HibernationFileSizeIsReadWithoutChangingTheSystem()
    {
        var bytes = WindowsSystemFeatures.HiberfilBytes();

        Assert.True(bytes is null or >= 0);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(-1, true)]
    [InlineData("invalid", null)]
    [InlineData(null, null)]
    public void HibernationReadsOnlyIntegerSettings(object? raw, bool? enabled)
    {
        var commands = new FeatureCommands { Hibernation = raw };
        var features = new WindowsSystemFeatures(commands);
        Assert.Equal(enabled, features.IsEnabled(SystemFeature.Hibernation));
        features.Set(SystemFeature.Hibernation, true);
        features.Set(SystemFeature.Hibernation, false);
        Assert.Equal([true, false], commands.HibernationChanges);
        Assert.Empty(commands.Scripts);
    }

    [Theory]
    [InlineData(" True\r\n", true)]
    [InlineData("False", false)]
    [InlineData("Unexpected", null)]
    public void MemoryCompressionUsesTheMmaAgentValue(string output, bool? expected)
    {
        var commands = new FeatureCommands { Output = output };
        Assert.Equal(expected, new WindowsSystemFeatures(commands).IsEnabled(SystemFeature.MemoryCompression));
        Assert.Equal(["(Get-MMAgent -ErrorAction Stop).MemoryCompression"], commands.Scripts);
        Assert.Empty(commands.HibernationChanges);
    }

    [Fact]
    public void MemoryCompressionReportsSysMainDependencyWhenTheCommandFails()
    {
        var commands = new FeatureCommands();
        var features = new WindowsSystemFeatures(commands);
        features.Set(SystemFeature.MemoryCompression, true);
        features.Set(SystemFeature.MemoryCompression, false);
        Assert.Equal(["Enable-MMAgent -MemoryCompression -ErrorAction Stop", "Disable-MMAgent -MemoryCompression -ErrorAction Stop"],
            commands.Scripts);

        var error = new Win32Exception();
        commands.Error = error;
        Assert.Null(features.IsEnabled(SystemFeature.MemoryCompression));
        var failure = Assert.Throws<InvalidOperationException>(() => features.Set(SystemFeature.MemoryCompression, true));
        Assert.Contains("SysMain", failure.Message);
        Assert.Same(error, failure.InnerException);

        Assert.Null(features.IsEnabled((SystemFeature)int.MaxValue));
        Assert.Throws<InvalidDataException>(() => features.Set((SystemFeature)int.MaxValue, true));
    }

    private sealed class FeatureCommands : ISystemFeatureCommands
    {
        public List<bool> HibernationChanges { get; } = [];
        public List<string> Scripts { get; } = [];
        public object? Hibernation { get; init; }
        public string Output { get; init; } = "";
        public Exception? Error { get; set; }

        public object? ReadHibernation() => Hibernation;
        public void SetHibernation(bool enabled) => HibernationChanges.Add(enabled);

        public string PowerShell(string command)
        {
            Scripts.Add(command);
            return Error is null ? Output : throw Error;
        }
    }
}
