using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class StorageGuardTests
{
    private const string Administrator = "S-1-5-32-544";
    private const string SystemAccount = "S-1-5-18";
    private const string OutsideAccount = "S-1-5-32-545";

    [Fact]
    public void MissingFolderIsCreatedOnlyForTrustedAccountsAndThenVerified()
    {
        using var fixture = new MenuFixture();
        var expected = Path.Combine(fixture.Directory, "NOVAIS boost");
        var root = new Folder(expected) { Exists = false };
        var result = AppStorage.Open(fixture.Directory, path =>
        {
            Assert.Equal(expected, path);
            return root;
        });
        Assert.Equal(expected, result);
        Assert.Equal([Administrator, SystemAccount], root.CreatedFor);
        Assert.Equal(1, root.PermissionReads);
    }

    [Theory]
    [InlineData(false, OutsideAccount, true, SystemAccount)]
    [InlineData(false, Administrator, false, SystemAccount)]
    [InlineData(false, Administrator, true, OutsideAccount)]
    [InlineData(true, Administrator, true, SystemAccount)]
    public void ProgramDataRejectsRedirectionOrAnyUntrustedAccess(bool redirected, string owner, bool protectedAccess, string allowed)
    {
        using var fixture = new MenuFixture();
        var root = new Folder(fixture.Directory) { Redirected = redirected, Permissions = new StoragePermissions(owner, protectedAccess, [allowed]) };
        var error = Assert.Throws<UnauthorizedAccessException>(() => AppStorage.Open(fixture.Directory, _ => root));
        Assert.Contains(redirected
            ? Strings.T("legacy.faa867f5ce538603", fixture.Directory)
            : Strings.T("legacy.59e1a39bcec87627", fixture.Directory), error.Message);
        Assert.Empty(root.CreatedFor);
        Assert.Equal(redirected ? 0 : 1, root.PermissionReads);
    }

    [Fact]
    public void ProgramDataMustBeKnownBeforeFolderIsOpened() =>
        Assert.Contains("ProgramData", Assert.Throws<InvalidOperationException>(() =>
            AppStorage.Open("", _ => throw new IOException("unexpected folder request"))).Message);

    private sealed class Folder(string fullPath) : IStorageFolder
    {
        public string FullPath => fullPath;
        public bool Exists { get; init; } = true;
        public bool Redirected { get; init; }
        public StoragePermissions Permissions { get; init; } = new(Administrator, true, [Administrator, SystemAccount]);
        public List<string> CreatedFor { get; } = [];
        public int PermissionReads { get; private set; }
        public void CreateRestricted(IReadOnlyList<string> accounts) => CreatedFor.AddRange(accounts);
        public bool IsRedirected() => Redirected;
        public StoragePermissions ReadPermissions() { PermissionReads++; return Permissions; }
    }
}
