using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed partial class TweakEngineTests
{
    public static TheoryData<string> DedicatedPrivacyPolicies()
    {
        var data = new TheoryData<string>();
        var privacyIds = DataCatalog.Privacy().Select(mapping => mapping.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var tweak in TweakCatalog.LoadEmbedded().Where(tweak => tweak.IndividualOnly && privacyIds.Contains(tweak.Id)))
            data.Add(tweak.Id);
        return data;
    }

    [Theory]
    [MemberData(nameof(DedicatedPrivacyPolicies))]
    public void PrivacyPolicyIsDocumentedIndividualAndReversible(string id)
    {
        var tweak = TweakCatalog.LoadEmbedded().Single(item => item.Id == id);
        var mapping = Assert.Single(DataCatalog.Privacy(), item => item.Id == id);
        var action = Assert.IsType<RegistryAction>(Assert.Single(tweak.Actions));
        Assert.Equal(mapping.Policy, action.ValueName);
        Assert.Equal(mapping.Source, tweak.Source);
        Assert.Equal(TweakEvidence.Documented, tweak.Evidence);
        foreach (var language in Strings.Languages)
            Assert.NotEqual(tweak.Name, Strings.In(language, tweak.Name));
        Assert.Empty(TweakLevels.Select([tweak], TweakLevel.Extreme));
        var os = Assert.IsType<OsCompatibility>(tweak.Compat.Os);
        Assert.Null(Compatibility.CheckOs(os, "26200", "Microsoft Windows 11 Pro"));
        Assert.NotNull(Compatibility.CheckOs(os, "26200", "Microsoft Windows 11 Home"));
        Assert.NotNull(Compatibility.CheckOs(os, "26200", null));

        var previous = RegistryValue.From(RegistryValueType.Dword, action.Expected!.Value.GetInt32() == 1 ? 0 : 1);
        _windows.Seed(action, previous);
        var engine = new TweakEngine(_windows, _windows, _windows, Snapshots, _log,
            compatibility: compat => Compatibility.CheckOs(compat.Os!, "26200", "Windows 11 Pro"));
        Assert.Single(engine.Apply(tweak));
        Assert.True(previous.Matches(_windows.Read(action).Value));
        Assert.Null(Snapshots.GetActive());
        Assert.Single(engine.Apply(tweak, dryRun: false));
        Assert.Empty(engine.Detect(tweak));
        Assert.True(action.Expected!.Matches(_windows.Read(action).Value));
        Assert.Single(engine.Revert(tweak.Id, dryRun: false));
        Assert.True(previous.Matches(_windows.Read(action).Value));
        Assert.Null(Snapshots.GetActive());
    }
}
