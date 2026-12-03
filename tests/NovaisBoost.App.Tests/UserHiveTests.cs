using NovaisBoost.App;
using Xunit;

namespace NovaisBoost.App.Tests;

public sealed class UserHiveTests
{
    private const string Sid = "S-1-5-21-1-2-3-1001";

    [Theory]
    [InlineData(true, "user", false)]
    [InlineData(false, null, true)]
    public void ExistingOrUnknownProfilesAreNeverLoadedOrUnloaded(bool loaded, string? profile, bool readsProfile)
    {
        using var log = new MenuFixture();
        var system = new HiveFixture { Loaded = loaded, Profile = profile };
        using (UserHive.Mount(Sid, log, system)) { }
        Assert.Equal(readsProfile ? ["check", "profile"] : ["check"], system.Operations);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void BootEnablesBothPrivilegesAndOnlyUnloadsAProfileItMounted(int result)
    {
        using var log = new MenuFixture();
        var system = new HiveFixture { Profile = "profile", Result = result };
        using (UserHive.Mount(Sid, log, system))
        {
            Assert.Equal(["check", "profile", "SeRestorePrivilege", "SeBackupPrivilege", "load"], system.Operations);
            Assert.Equal(Path.Combine("profile", "NTUSER.DAT"), system.LoadFile);
        }
        if (result == 0)
        {
            Assert.Equal("unload", system.Operations[^1]);
            Assert.Empty(log.Messages);
        }
        else
        {
            Assert.DoesNotContain("unload", system.Operations);
            Assert.Contains(log.Messages, message => message.Contains("erro 5", StringComparison.Ordinal));
        }
    }

    private sealed class HiveFixture : IUserHiveSystem
    {
        public List<string> Operations { get; } = [];
        public bool Loaded { get; init; }
        public string? Profile { get; init; }
        public int Result { get; init; }
        public string? LoadFile { get; private set; }

        public bool IsLoaded(string sid)
        {
            Assert.Equal(Sid, sid);
            Operations.Add("check");
            return Loaded;
        }

        public string? ProfileFolder(string sid)
        {
            Assert.Equal(Sid, sid);
            Operations.Add("profile");
            return Profile;
        }

        public void EnablePrivilege(string name) => Operations.Add(name);

        public int Load(string sid, string file)
        {
            Assert.Equal(Sid, sid);
            LoadFile = file;
            Operations.Add("load");
            return Result;
        }

        public void Unload(string sid)
        {
            Assert.Equal(Sid, sid);
            Operations.Add("unload");
        }
    }
}
