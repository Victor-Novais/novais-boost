using NovaisBoost.App;
using NovaisBoost.Core;
using Xunit;

namespace NovaisBoost.App.Tests;

public sealed class StorePackageTests
{
    private const string AppName = "Vendor.Example";
    private const string FullName = "Vendor.Example_1.0_x64__vendor";
    private const string StoreId = "ExampleStoreId";

    [Fact]
    public void RemovalProtectsSystemPackagesAndRefreshesTheCurrentUserCache()
    {
        using var log = new MenuFixture();
        var system = new StoreFixture();
        system.Packages.AddRange([new(AppName, FullName, () => false), new("Windows.Example", "framework", () => true)]);
        var packages = new WindowsAppxPackages(log, system);

        Assert.True(packages.IsInstalled("vendor.example"));
        Assert.False(packages.IsInstalled("missing"));
        Assert.Throws<InvalidOperationException>(() => packages.Remove("missing"));
        Assert.Throws<InvalidOperationException>(() => packages.Remove("Windows.Example"));
        Assert.Empty(system.Removed);
        Assert.Equal(1, system.Enumerations);

        packages.Remove(AppName);
        Assert.Equal([FullName], system.Removed);
        Assert.False(packages.IsInstalled(AppName));
        Assert.Equal(2, system.Enumerations);
        Assert.Contains(log.Messages, message => message.Contains(FullName, StringComparison.Ordinal));
    }

    [Fact]
    public void RefusedRemovalReportsTheDeploymentErrorAndRetainsTheCache()
    {
        using var log = new MenuFixture();
        var system = new StoreFixture { RemovalError = new UnauthorizedAccessException() };
        system.Packages.Add(new(AppName, FullName, () => false));
        var packages = new WindowsAppxPackages(log, system);

        var error = Assert.Throws<InvalidOperationException>(() => packages.Remove(AppName));
        Assert.Contains("0x80070005", error.Message);
        Assert.Contains("deployment refused", error.Message);
        Assert.True(packages.IsInstalled(AppName));
        Assert.Equal(1, system.Enumerations);
    }

    [Fact]
    public void ReinstallationUsesAnExactStoreIdAndVerifiesThePackageIsPresent()
    {
        using var log = new MenuFixture();
        var system = new StoreFixture();
        var packages = new WindowsAppxPackages(log, system);
        Assert.False(packages.IsInstalled(AppName));
        Assert.Contains(Strings.T("legacy.c86511dd71940744", AppName), Assert.Throws<InvalidOperationException>(() => packages.Install(AppName, StoreId)).Message);

        system.PackageAfterInstall = new(AppName, FullName, () => false);
        packages.Install(AppName, StoreId);
        Assert.True(packages.IsInstalled(AppName));
        Assert.Equal(["install", "--id", StoreId, "--source", "msstore", "--exact", "--accept-package-agreements",
            "--accept-source-agreements", "--silent", "--disable-interactivity"], system.Arguments);
        Assert.Contains(log.Messages, message => message.Contains(StoreId, StringComparison.Ordinal));
    }

    [Fact]
    public void ReinstallationReportsMissingWingetAndKeepsTheUnderlyingTimeout()
    {
        using var log = new MenuFixture();
        var system = new StoreFixture { Winget = null };
        var packages = new WindowsAppxPackages(log, system);
        Assert.Contains("winget", Assert.Throws<InvalidOperationException>(() => packages.Install(AppName, StoreId)).Message);
        Assert.Empty(system.Arguments);

        system.Winget = "winget.exe";
        system.InstallError = new TimeoutException();
        Assert.Same(system.InstallError, Assert.Throws<InvalidOperationException>(() => packages.Install(AppName, StoreId)).InnerException);
        Assert.Equal(0, system.Enumerations);

        system.InstallError = new System.ComponentModel.Win32Exception(5, "access denied");
        var error = Assert.Throws<InvalidOperationException>(() => packages.Install(AppName, StoreId));
        Assert.Same(system.InstallError, error.InnerException);
        Assert.Contains("access denied", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class StoreFixture : IStorePackageSystem
    {
        public List<StorePackage> Packages { get; } = [];
        public List<string> Removed { get; } = [];
        public int Enumerations { get; private set; }
        public string? Winget { get; set; } = "winget.exe";
        public string[] Arguments { get; private set; } = [];
        public Exception? InstallError { get; set; }
        public Exception? RemovalError { get; init; }
        public StorePackage? PackageAfterInstall { get; set; }

        public IEnumerable<StorePackage> PackagesForCurrentUser()
        {
            Enumerations++;
            return Packages;
        }

        public (Exception? Error, string Text) Remove(string fullName)
        {
            Removed.Add(fullName);
            if (RemovalError is not null)
                return (RemovalError, "deployment refused");
            Packages.RemoveAll(package => package.FullName == fullName);
            return (null, "");
        }

        public string? WingetPath() => Winget;

        public void RunWinget(string path, params string[] arguments)
        {
            Assert.Equal(Winget, path);
            Arguments = arguments;
            if (InstallError is not null)
                throw InstallError;
            if (PackageAfterInstall is not null)
                Packages.Add(PackageAfterInstall);
        }
    }
}
