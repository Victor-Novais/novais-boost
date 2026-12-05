using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class GuiActionPolicyTests
{
    [Theory]
    [InlineData(19044)]
    [InlineData(19045)]
    [InlineData(21999)]
    public void Windows10AndOlderBuildsNeverEnableGuiWrites(int build)
    {
        var actions = GuiActionPolicy.ForWindowsBuild(build);
        Assert.False(actions.CanApply);
        Assert.False(actions.CanRevert);
        Assert.False(string.IsNullOrWhiteSpace(actions.RestrictionReason));
    }

    [Theory]
    [InlineData(22000)]
    [InlineData(26100)]
    public void Windows11BuildsEnableGuiWrites(int build) =>
        Assert.Equal(new GuiActionAvailability(true, true, null), GuiActionPolicy.ForWindowsBuild(build));

    [Fact]
    public void ReadOnlyBuildsHaveALocalizedReasonToKeepVisible()
    {
        var language = Strings.Language;
        try
        {
            Strings.Use(Strings.Portuguese);
            Assert.Contains("Windows 10", GuiActionPolicy.ForWindowsBuild(19045).RestrictionReason);
            Strings.Use(Strings.English);
            Assert.Contains("Windows 10", GuiActionPolicy.ForWindowsBuild(19045).RestrictionReason);
        }
        finally
        {
            Strings.Use(language);
        }
    }
}
