using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class BetaInstallationIdentityTests
{
    [Fact]
    public void TwoIndependentProfilesGetDifferentRandomGuidsSavedInSettingsJson()
    {
        using var firstDirectory = new TempDirectory();
        using var secondDirectory = new TempDirectory();

        var first = BetaInstallationIdentity.Ensure(AppSettings.Default, firstDirectory.Path);
        var second = BetaInstallationIdentity.Ensure(AppSettings.Default, secondDirectory.Path);

        Assert.True(first.Created);
        Assert.True(second.Created);
        Assert.NotEqual(first.InstallationId, second.InstallationId);
        Assert.True(Guid.TryParseExact(first.InstallationId, "D", out var firstGuid));
        Assert.True(Guid.TryParseExact(second.InstallationId, "D", out var secondGuid));
        Assert.NotEqual(Guid.Empty, firstGuid);
        Assert.NotEqual(Guid.Empty, secondGuid);
        Assert.Equal(first.InstallationId, Load(firstDirectory.Path).BetaOrDefault.InstallationId);
        Assert.Equal(second.InstallationId, Load(secondDirectory.Path).BetaOrDefault.InstallationId);
    }

    [Fact]
    public void ExistingIdentifierIsStableAndNeverCallsTheRandomSourceAgain()
    {
        using var directory = new TempDirectory();
        var initial = BetaInstallationIdentity.Ensure(AppSettings.Default, directory.Path);
        var loaded = Load(directory.Path);

        var existing = BetaInstallationIdentity.Ensure(loaded, directory.Path, () => throw new InvalidOperationException("should not generate"));

        Assert.False(existing.Created);
        Assert.Equal(initial.InstallationId, existing.InstallationId);
    }

    [Fact]
    public void RejectsAnEmptyIdentifierFromTheGeneratorAndInvalidStoredValues()
    {
        using var directory = new TempDirectory();
        Assert.Throws<InvalidOperationException>(() => BetaInstallationIdentity.Ensure(AppSettings.Default, directory.Path, () => Guid.Empty));

        var settings = AppSettings.Default with { Beta = new BetaSettings(InstallationId: "not-a-guid") };
        Assert.Throws<InvalidDataException>(() => AppSettings.Parse(settings.Serialize()));
    }

    private sealed class TempDirectory : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory().FullName;

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }

    private static AppSettings Load(string directory) => AppSettings.Parse(File.ReadAllText(Path.Combine(directory, AppSettings.FileName)));
}
