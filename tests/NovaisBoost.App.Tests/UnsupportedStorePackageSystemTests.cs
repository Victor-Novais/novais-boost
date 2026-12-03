using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class UnsupportedStorePackageSystemTests
{
    [Fact]
    public void PortableFallbackReportsUnsupportedOperationsWithoutCallingWindowsApis()
    {
        var system = new UnsupportedStorePackageSystem();

        Assert.Empty(system.PackagesForCurrentUser());
        var (error, text) = system.Remove("fixture.package");
        Assert.IsType<PlatformNotSupportedException>(error);
        Assert.Contains("Windows", text, StringComparison.Ordinal);
        Assert.Null(system.WingetPath());
        Assert.Throws<PlatformNotSupportedException>(() => system.RunWinget("winget.exe", "uninstall", "fixture.package"));
    }
}
