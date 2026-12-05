using System.Buffers.Binary;
using System.ComponentModel;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class AdapterReplayTests
{
    [WindowsFact]
    public void DefaultPresetDiscoveryReturnsNoEntriesWhenNoGamesAreInstalled()
    {
        Assert.Empty(GamePresetFiles.Find(Array.Empty<InstalledGame>()));
    }

    [Fact]
    public void ScheduledTaskAdapterReadsXmlAndOnlyRequestsTheSelectedOperation()
    {
        using var fixture = new MenuFixture();
        var commands = new List<string>();
        var responses = new Queue<string>([
            """preamble <?xml version="1.0"?><Task xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task"><Settings><Enabled>false</Enabled></Settings></Task>""",
            """<Task xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task"><Settings /></Task>"""]);
        var tasks = new WindowsScheduledTasks(fixture, (program, arguments) =>
        {
            commands.Add(program + " " + string.Join(' ', arguments));
            if (arguments[0] == "/change")
                return "";
            if (!responses.TryDequeue(out var xml))
                throw new Win32Exception(2);
            return xml;
        });

        Assert.Equal(new TaskState(true, false), tasks.Get(@"\Fixture\Job"));
        Assert.Equal(new TaskState(true, true), tasks.Get(@"\Fixture\Job"));
        Assert.Equal(new TaskState(false, false), tasks.Get(@"\Fixture\Job"));
        tasks.SetEnabled(@"\Fixture\Job", true);
        tasks.SetEnabled(@"\Fixture\Job", false);
        Assert.Equal([
            @"schtasks.exe /change /tn \Fixture\Job /enable", @"schtasks.exe /change /tn \Fixture\Job /disable"
        ], commands.TakeLast(2));
        Assert.Contains("não encontrada", Assert.Single(fixture.Messages));
    }

    [Fact]
    public void PowerPlanAdapterFallsBackToHighPerformanceAndRefusesDeletingTheActivePlan()
    {
        var plan = new PowerPlanAction(Guid.NewGuid(), "Fixture", Guid.NewGuid(), [new(Guid.NewGuid(), Guid.NewGuid(), 10, 20)]);
        var system = new PowerDouble { Exists = false, ActiveId = plan.Id, RejectTemplate = plan.Template };
        var adapter = new WindowsPowerPlans(system);

        Assert.False(adapter.Read(plan).Exists);
        adapter.Write(plan, new PowerPlanState(false, null));
        Assert.Empty(system.Commands);
        adapter.Write(plan, new PowerPlanState(true, plan.Settings));
        Assert.Equal(["/duplicatescheme", "/duplicatescheme", "/changename", "/setacvalueindex", "/setdcvalueindex", "/setactive"],
            system.Commands.Select(args => args[0]));
        Assert.Equal("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c", system.Commands[1][1]);
        Assert.Equal("10", system.Commands[3][^1]);
        Assert.Equal("20", system.Commands[4][^1]);
        var readback = Assert.Single(adapter.Read(plan).Settings!);
        Assert.Equal((31u, 54u), (readback.Ac, readback.Dc));
        Assert.Throws<InvalidOperationException>(() => adapter.Write(plan, new PowerPlanState(false, null)));
        system.ActiveId = Guid.NewGuid();
        adapter.Write(plan, new PowerPlanState(false, null));
        Assert.Equal("/delete", system.Commands[^1][0]);
        system.Exists = true;
        system.ReadError = 5;
        Assert.Equal(5, Assert.Throws<Win32Exception>(() => adapter.Read(plan)).NativeErrorCode);
    }

    [Theory]
    [InlineData(0u, false)]
    [InlineData(0u, true)]
    [InlineData(1058u, false)]
    [InlineData(0x80070422u, false)]
    [InlineData(5u, false)]
    public void RestorePointsAcceptOnlyAVerifiedNewOrRecentPoint(uint code, bool reuse)
    {
        var now = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Local);
        var existing = new WindowsRestorePoint(45, now.AddMinutes(-1), "another application");
        var fresh = new WindowsRestorePoint(46, now, "NOVAIS boost");
        var system = new RestoreDouble(now, code, [existing], reuse ? [existing] : [existing, fresh]);
        var provider = new WindowsRestorePoints(system);

        if (code == 0)
            Assert.Equal(new RestorePoint(reuse ? 45 : 46, reuse), provider.Ensure());
        else if (code is 1058 or 0x80070422)
            Assert.Throws<SystemProtectionDisabledException>(() => provider.Ensure());
        else
            Assert.Contains("0x00000005", Assert.Throws<InvalidOperationException>(() => provider.Ensure()).Message);
        Assert.Equal("NOVAIS boost", Assert.Single(system.Requests));
    }

    [Fact]
    public void RestorePointsRejectEmptyAndStaleListsEvenWhenWmiReportsSuccess()
    {
        var now = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Local);
        Assert.Throws<SystemProtectionDisabledException>(() => new WindowsRestorePoints(new RestoreDouble(now, 0, [], [])).Ensure());
        var stale = new WindowsRestorePoint(46, now.AddDays(-5), "NOVAIS boost");
        Assert.Contains(Strings.T("legacy.38efcd46a7caa862"), Assert.Throws<InvalidOperationException>(() =>
            new WindowsRestorePoints(new RestoreDouble(now, 0, [stale], [stale])).Ensure()).Message);
    }

    [Fact]
    public void RecycleBinCountsOnlyOldFixtureFilesAndDirectoriesAndPreviewLeavesThemIntact()
    {
        using var fixture = new MenuFixture();
        const string sid = "fixture";
        var now = DateTime.UnixEpoch.AddDays(400);
        var folder = Directory.CreateDirectory(Path.Combine(fixture.Directory, "$Recycle.Bin", sid));
        var oldFile = Path.Combine(folder.FullName, "$Rold");
        File.WriteAllBytes(oldFile, [1, 2, 3]);
        var oldDir = Directory.CreateDirectory(Path.Combine(folder.FullName, "$Rdir"));
        File.WriteAllBytes(Path.Combine(oldDir.FullName, "payload"), [1, 2, 3, 4]);
        File.WriteAllBytes(Path.Combine(folder.FullName, "$Iold"), RecycleHeader(now.AddDays(-31)));
        File.WriteAllBytes(Path.Combine(folder.FullName, "$Idir"), RecycleHeader(now.AddDays(-31)));
        File.WriteAllBytes(Path.Combine(folder.FullName, "$Irecent"), RecycleHeader(now));
        File.WriteAllBytes(Path.Combine(folder.FullName, "$Ibroken"), [0]);

        Assert.Equal(0, Cleaner.CleanRecycleBin([fixture.Directory], null, true, fixture, now).Files);
        var simulated = Cleaner.CleanRecycleBin([Path.Combine(fixture.Directory, "absent"), fixture.Directory], sid, true, fixture, now);
        Assert.Equal((2, 7L, 0), (simulated.Files, simulated.Bytes, simulated.Skipped));
        Assert.True(File.Exists(oldFile));
        Assert.True(oldDir.Exists);
        var cleaned = Cleaner.CleanRecycleBin([fixture.Directory], sid, false, fixture, now);
        Assert.Equal(simulated, cleaned);
        Assert.Equal(["$Ibroken", "$Irecent"], folder.GetFiles().Select(item => item.Name).Order(StringComparer.Ordinal));
        Assert.Empty(folder.GetDirectories());
    }

    [Fact]
    public void QuickBenchmarkReportsFourMeasurementsAndRemovesItsTemporaryFile()
    {
        using var fixture = new MenuFixture();
        var result = QuickBenchRunner.Run(fixture.Directory, TimeSpan.FromMilliseconds(300), 2, 1L << 20, 4L << 20, unbuffered: false);
        Assert.All(new[] { result.CpuSingleScore, result.CpuMultiScore, result.MemoryMbps, result.DiskMbps },
            value => Assert.True(double.IsFinite(value) && value > 0));
        Assert.Empty(Directory.GetFileSystemEntries(fixture.Directory));
    }

    [Fact]
    public void PresetResolverFindsOnlyExistingAccountFilesAndKeepsThePlainFileForReview()
    {
        using var fixture = new MenuFixture();
        var steam = Directory.CreateDirectory(Path.Combine(fixture.Directory, "SteamAccount"));
        var accountFolder = Directory.CreateDirectory(Path.Combine(fixture.Directory, "accounts", "profile1"));
        File.WriteAllText(Path.Combine(steam.FullName, "video.txt"), "config");
        File.WriteAllText(Path.Combine(accountFolder.FullName, "video.ini"), "config");
        Directory.CreateDirectory(Path.Combine(fixture.Directory, "accounts", "profile2"));
        var game = DataCatalog.Games().Single(item => item.Id == "cs2");
        PresetFile[] files = [
            new("{steamUserdata}/video.txt", ConfigFormat.KeyValue, []),
            new(@"%USERPROFILE%\accounts\*\video.ini", ConfigFormat.Ini, []),
            new("%USERPROFILE%/plain.cfg", ConfigFormat.Cfg, []),
            new("%USERPROFILE%/literal*.cfg", ConfigFormat.Cfg, []),
            new("%USERPROFILE%/accounts/*/", ConfigFormat.Cfg, []),
            new("%USERPROFILE%/accounts/*/nested/*.ini", ConfigFormat.Ini, []),
            new("%USERPROFILE%/missing/*/video.ini", ConfigFormat.Ini, []),
            new("{unresolved}/absent", ConfigFormat.Cfg, [])
        ];
        var preset = new GamePreset(game.Id, game.Name, [], false, TweakEvidence.Documented, "1.2.3.4", "2026-12-03", [], "", files);
        var found = GamePresetFiles.Find([new InstalledGame(game, "cs2.exe")], [preset, preset with { Id = "unknown" }],
            new Dictionary<string, string> { ["%USERPROFILE%"] = fixture.Directory }, [("10", steam.FullName), ("11", fixture.Directory)],
            _ => "1.2.3.4");
        var entries = Assert.Single(found).Files;
        Assert.Equal(["10", "profile1", null, null, null, null], entries.Select(item => item.Account));
        Assert.Equal("plain.cfg", Path.GetFileName(entries[2].Path));
        Assert.False(File.Exists(entries[2].Path));
        Assert.EndsWith("literal*.cfg", entries[3].Path, StringComparison.Ordinal);
        Assert.EndsWith("accounts/*/", entries[4].Path, StringComparison.Ordinal);
        Assert.EndsWith("accounts/*/nested/*.ini", entries[5].Path, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("1.2.3.5")]
    [InlineData("unknown")]
    public void ASecondUnverifiedInstallationBlocksTheSharedPreset(string? version)
    {
        var game = DataCatalog.Games().Single(item => item.Id == "cs2");
        var preset = DataCatalog.Presets().Single(item => item.Id == game.Id) with { TestedVersion = "1.2.3.4" };
        var files = GamePresetFiles.Find([new InstalledGame(game, "first.exe"), new InstalledGame(game, "second.exe")],
            [preset], new Dictionary<string, string>(), [], path => path == "first.exe" ? "1.2.3.4" : version);
        Assert.Empty(files);
    }

    private static byte[] RecycleHeader(DateTime deleted)
    {
        var bytes = new byte[24];
        BinaryPrimitives.WriteInt64LittleEndian(bytes, 2);
        BinaryPrimitives.WriteInt64LittleEndian(bytes.AsSpan(16), deleted.ToFileTimeUtc());
        return bytes;
    }

    private sealed class PowerDouble : IWindowsPowerSystem
    {
        public bool Exists { get; set; }
        public Guid ActiveId { get; set; }
        public Guid RejectTemplate { get; init; }
        public uint ReadError { get; set; }
        public List<string[]> Commands { get; } = [];
        public uint Probe(Guid scheme) => Exists ? 0u : 2u;
        public (uint Error, uint Value) Read(Guid scheme, Guid subgroup, Guid setting, bool pluggedIn) => (ReadError, pluggedIn ? 31u : 54u);
        public Guid Active() => ActiveId;
        public void Run(params string[] args)
        {
            Commands.Add(args);
            if (args[0] == "/duplicatescheme")
            {
                if (args[1] == RejectTemplate.ToString("D")) throw new Win32Exception(2);
                Exists = true;
            }
        }
    }

    private sealed class RestoreDouble(DateTime time, uint result, WindowsRestorePoint[] before, WindowsRestorePoint[] after) : IWindowsRestorePointSystem
    {
        private int _reads;
        public List<string> Requests { get; } = [];
        public TimeSpan Frequency() => TimeSpan.FromHours(24);
        public WindowsRestorePoint[] ReadPoints() => _reads++ == 0 ? before : after;
        public uint Request(string description) { Requests.Add(description); return result; }
        public DateTime LocalTime() => time;
    }
}
