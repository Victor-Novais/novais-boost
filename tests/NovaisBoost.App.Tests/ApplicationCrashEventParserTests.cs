using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class ApplicationCrashEventParserTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1000, @"C:\Games\game.exe", "game.exe")]
    [InlineData(1002, @"C:\Games\game.exe", "game.exe")]
    public void ParsesNamedApplicationEventData(int eventId, string path, string name)
    {
        var xml = $"<Event><System><EventID>{eventId}</EventID></System><EventData><Data Name=\"AppName\">{name}</Data><Data Name=\"AppPath\">{path}</Data></EventData></Event>";

        var crash = ApplicationCrashEventParser.Parse(xml, At);

        Assert.NotNull(crash);
        Assert.Equal(eventId, crash.EventId);
        Assert.Equal(path, crash.ExecutablePath);
        Assert.Equal(name, crash.ExecutableName);
        Assert.Equal(At, crash.Timestamp);
    }

    [Fact]
    public void SkipsUnrelatedOrMalformedEvents()
    {
        Assert.Null(ApplicationCrashEventParser.Parse("<Event><System><EventID>4101</EventID></System></Event>", At));
        Assert.Null(ApplicationCrashEventParser.Parse("not xml", At));
    }

    [Fact]
    public void ParsesClassicApplicationHangDataWithoutNamedFields()
    {
        var xml = "<Event><System><EventID>1002</EventID></System><EventData>" +
            "<Data>game.exe</Data><Data>1.0</Data><Data>20</Data><Data>start</Data><Data>end</Data>" +
            "<Data>C:\\Games\\game.exe</Data></EventData></Event>";

        var crash = ApplicationCrashEventParser.Parse(xml, At);

        Assert.NotNull(crash);
        Assert.Equal("game.exe", crash.ExecutableName);
        Assert.Equal(@"C:\Games\game.exe", crash.ExecutablePath);
        Assert.Equal(1002, crash.EventId);
    }

    [Fact]
    public void ParsesClassicApplicationErrorExecutablePathByItsStableDataPosition()
    {
        var xml = "<Event><System><EventID>1000</EventID></System><EventData>" +
            "<Data>game.exe</Data><Data>1.0</Data><Data>stamp</Data><Data>module.dll</Data><Data>1.0</Data>" +
            "<Data>stamp</Data><Data>exception</Data><Data>offset</Data><Data>123</Data><Data>created</Data>" +
            "<Data>C:\\Games\\game.exe</Data></EventData></Event>";

        var crash = ApplicationCrashEventParser.Parse(xml, At);

        Assert.NotNull(crash);
        Assert.Equal("game.exe", crash.ExecutableName);
        Assert.Equal(@"C:\Games\game.exe", crash.ExecutablePath);
        Assert.Equal(1000, crash.EventId);
    }

    [Theory]
    [InlineData(@"??\D:\Reports", @"D:\Reports")]
    [InlineData(@"\??\E:\Reports", @"E:\Reports")]
    public void ResolvesSupportedLocalLiveKernelReportRedirects(string redirect, string expected) =>
        Assert.Equal(expected, WindowsHardwareProbe.ResolveLiveKernelReportsPath(@"C:\Windows", redirect));

    [Fact]
    public void LiveKernelReportPathIsReadOnlyAndFailsClosedForUnsupportedLocations()
    {
        Assert.Equal(@"C:\Windows\LiveKernelReports", WindowsHardwareProbe.ResolveLiveKernelReportsPath(@"C:\Windows", null));
        Assert.Null(WindowsHardwareProbe.ResolveLiveKernelReportsPath(@"C:\Windows", @"\\server\reports"));
        Assert.Null(WindowsHardwareProbe.ResolveLiveKernelReportsPath(@"C:\Windows", "relative\\reports"));
    }
}
