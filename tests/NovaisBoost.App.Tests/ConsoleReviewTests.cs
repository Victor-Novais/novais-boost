using NovaisBoost.App;
using NovaisBoost.Core;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class ConsoleReviewTests
{
    [Fact]
    public void FirstSnapshotPublishesHardwareReadingsToTheSessionOnce()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        Assert.Empty(app.Measurements.Report());
        var pc = app.Pc;
        var reports = app.Measurements.Report();
        Assert.Same(pc, app.Pc);
        Assert.Contains(reports, report => report.MetricId == "SY-01" && report.Latest?.Text is { Length: > 0 });
        Assert.Equal(reports.Count, app.Measurements.Report().Count);
        Assert.All(reports, report => Assert.Equal(1, report.Statistics?.Count ?? 1));
    }

    [Fact]
    public void MenuCanReviewExcludeApplyAndRevertWithABackup()
    {
        using var fixture = new MenuFixture();
        var first = MenuFixture.Tweak("first", "A [Primeiro]");
        var second = MenuFixture.Tweak("second", "B Segundo");
        var original = RegistryValue.From(RegistryValueType.Dword, 9);
        fixture.Values[first.Id] = original;
        var app = fixture.Create([first, second]);
        fixture.BeforeWrite = action =>
        {
            Assert.Equal(first.Id, action.ValueName);
            var active = Assert.IsType<SnapshotInfo>(app.Snapshots.GetActive());
            Assert.True(active.Pending);
            Assert.Equal(47, active.RestorePointNumber);
            Assert.Contains("first", File.ReadAllText(active.Path));
        };

        var output = Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "x\n2\n1\nD\nP\n2; inválido\nA\nS\n\n8\n1\nN\n8\n1\nS\n0\n");

        Assert.Contains(Strings.T("menu.invalid", 11), output);
        Assert.Contains("A [Primeiro]", output);
        Assert.Contains("B Segundo", output);
        LocalizedAssert.Contains("1 ajuste(s) aplicados", "1 adjustment(s) applied", output);
        LocalizedAssert.Contains("aplicado e confirmado", "applied and verified", output);
        LocalizedAssert.Contains("Reversão concluída", "Reversal complete", output);
        Assert.Contains("Reversão cancelada.", fixture.Messages);
        Assert.Equal(["restore-point", "write:first", "restore-point", "write:first"], fixture.Events);
        Assert.Equal(original.Kind, fixture.Values[first.Id].Kind);
        Assert.Equal(9, fixture.Values[first.Id].Value.GetInt32());
        Assert.False(fixture.Values.ContainsKey(second.Id));
        Assert.Null(app.Snapshots.GetActive());
    }

    [Theory]
    [InlineData("2\n1\nD\n0\n0\n")]
    [InlineData("2\n1\nA\nN\n0\n")]
    [InlineData("2\n1\nP\n1\n0\n")]
    [InlineData("2\n3\nN\n0\n")]
    public void LeavingOrRejectingTheReviewDoesNotStartABackup(string input)
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("safe", "Ajuste disponível")]);
        var output = Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, input);

        Assert.Contains(Strings.T("menu.universal"), output, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(fixture.Events);
        Assert.Null(app.Snapshots.GetActive());
    }

    [Fact]
    public void IndividualReviewListsExperimentalTweaksAndSkipsUnreadableOrSatisfiedSettings()
    {
        using var fixture = new MenuFixture();
        var applied = MenuFixture.Tweak("applied", "A Ajuste pronto");
        var unreadable = MenuFixture.Tweak("unreadable", "B Ajuste sem acesso");
        var experimental = MenuFixture.Tweak("experimental", "C Experimental") with { Evidence = TweakEvidence.Experimental };
        fixture.Values[applied.Id] = RegistryValue.From(RegistryValueType.Dword, 1);
        fixture.BeforeRead = action =>
        {
            if (action.ValueName == unreadable.Id)
                throw new UnauthorizedAccessException("chave [bloqueada]");
        };
        var app = fixture.Create([applied, unreadable, experimental]);

        var output = Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "2\n4\n1 2 3 99 3\n0\n0\n");

        Assert.Contains("chave [bloqueada]", output);
        Assert.Contains("C Experimental", output);
        LocalizedAssert.Contains("Efeito não comprovado", "Unproven effect", output);
        LocalizedAssert.Contains("1 ajuste(s) já estavam aplicados", "1 adjustment(s) were already applied", output);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void RefusedRestorePointPreventsTheWriteAndKeepsTheMenuUsable()
    {
        using var fixture = new MenuFixture();
        fixture.PointFailure = new SystemProtectionDisabledException();
        var app = fixture.Create([MenuFixture.Tweak("safe", "Ajuste disponível")]);

        var output = Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "2\n1\nA\nS\nN\n8\n0\n0\n");

        Assert.Contains(Strings.T("legacy.836a54c4c5d0c08f"), output);
        LocalizedAssert.Contains("Nenhum backup ativo", "There is no active backup", output);
        Assert.Equal(["restore-point"], fixture.Events);
        Assert.Empty(fixture.Values);
    }

    [Fact]
    public void FailedWriteRollsBackBeforeTheNextTweakAndIsVisibleInTheMenu()
    {
        using var fixture = new MenuFixture();
        var first = MenuFixture.Tweak("first", "A Falha");
        var second = MenuFixture.Tweak("second", "B Funciona");
        fixture.BeforeWrite = action =>
        {
            if (action.ValueName == first.Id)
                throw new IOException("o adaptador recusou [a gravação]");
        };
        var app = fixture.Create([first, second]);

        var output = Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "2\n1\nA\nS\n\n0\n");

        Assert.Contains("o adaptador recusou [a gravação]", output);
        Assert.Contains("1 falharam", output);
        Assert.Equal(["restore-point", "write:first", "write:second"], fixture.Events);
        Assert.False(fixture.Values.ContainsKey(first.Id));
        Assert.Equal(["second"], Assert.IsType<SnapshotInfo>(app.Snapshots.GetActive()).TweakIds);
    }

    [Fact]
    public void FailedBackupExportPreventsEveryWrite()
    {
        using var fixture = new MenuFixture();
        File.WriteAllText(Path.Combine(fixture.Directory, "backups"), "fixture obstruction");
        var app = fixture.Create([MenuFixture.Tweak("safe", "Ajuste disponível")]);

        var output = Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "2\n1\nA\nS\n0\n");

        Assert.Contains("1 falharam", output);
        Assert.Equal(["restore-point"], fixture.Events);
        Assert.Empty(fixture.Values);
        Assert.Null(app.Snapshots.GetActive());
    }

    [Fact]
    public void DiskFullDuringBackupLeavesNoPartialSnapshotAndDoesNotApply()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("safe", "Ajuste disponível")], snapshotWriter: (stream, _) =>
        {
            stream.WriteByte(0x7b);
            throw new IOException("disco cheio", unchecked((int)0x80070070));
        });

        var output = Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "2\n1\nA\nS\n0\n");

        Assert.Contains("disco cheio", output);
        Assert.Equal(["restore-point"], fixture.Events);
        Assert.Null(app.Snapshots.GetActive());
        Assert.Empty(System.IO.Directory.GetFiles(Path.Combine(fixture.Directory, "backups"), "*", SearchOption.AllDirectories));
    }

    internal static string Draw(Action<ConsoleUi> action, AppServices app, string input, int width = 140, ConsoleKey[]? keys = null)
    {
        using var display = new TestConsole().Width(width);
        if (keys is not null)
        {
            display.Interactive();
            foreach (var key in keys)
                display.Input.PushKey(key);
        }
        var previous = AnsiConsole.Console;
        var previousIn = Console.In;
        using var reader = new StringReader(input);
        AnsiConsole.Console = display;
        Console.SetIn(reader);
        try { action(new ConsoleUi(app)); return display.Output; }
        finally { Console.SetIn(previousIn); AnsiConsole.Console = previous; }
    }
}

internal sealed class MenuFixture : IDisposable, IRegistry, IServiceController, IPowerConfig, IRestorePointProvider, IActionLog, IHardwareProbe
{
    private const string Owner = "menu-tests";
    private readonly DirectoryInfo _directory = System.IO.Directory.CreateTempSubdirectory();

    public string Directory => _directory.FullName;
    public List<string> Events { get; } = [];
    public List<string> Messages { get; } = [];
    public Dictionary<string, RegistryValue> Values { get; } = new(StringComparer.Ordinal);
    public Action<RegistryAction>? BeforeRead { get; set; }
    public Action<RegistryAction>? BeforeWrite { get; set; }
    public Exception? PointFailure { get; set; }
    public HardwareSnapshot Hardware { get; set; } = new(DateTimeOffset.UnixEpoch,
        new OsInfo("Windows de teste", "26200", "25H2", TimeSpan.FromHours(1), FormFactor.Desktop, false),
        null, [], null, null, [], [], [], [], null, new SystemFlags(true, true, false, false), [], []);

    public AppServices Create(IReadOnlyList<TweakDefinition> catalog, IReadOnlyList<InstalledGame>? games = null,
        Action<Stream, Action<Stream>>? snapshotWriter = null, IBootProtectionSystem? bootSystem = null,
        INetworkDiagnostics? network = null, IDnsSettings? dns = null, IMaintenanceSystem? maintenance = null,
        IViewTools? viewTools = null, IConfigFiles? configs = null, Func<AppRuntime, AppRuntime>? configure = null,
        Func<CpuTopology?>? cpuTopologyReader = null, Func<TweakDefinition, string?>? optimizationPolicy = null)
    {
        var readTopology = cpuTopologyReader ?? (() => new CpuTopology([], new Dictionary<byte, long> { [0] = 32L << 20 }));
        var snapshots = snapshotWriter is null ? new SnapshotManager(Directory, Owner, this, this) :
            new SnapshotManager(Directory, Owner, this, this, snapshotWriter);
        var engine = new TweakEngine(this, this, this, snapshots, this,
            compatibility: compatibility => Compatibility.Check(compatibility, Hardware, readTopology()),
            dns: dns, configs: configs, optimizationPolicy: optimizationPolicy);
        var runtime = new AppRuntime(this, engine, catalog, () => games ?? [], () => [],
            bootSystem, network, MaintenanceSystem: maintenance, ViewTools: viewTools);
        return new AppServices(Directory, this, Owner, snapshots, _ => configure?.Invoke(runtime) ?? runtime, readTopology);
    }

    public static TweakDefinition Tweak(string id, string name) =>
        new(id, name, "Descrição de teste", "Grupo", TweakLevel.Safe, TweakEvidence.Documented, "Baixo", false, new([], []),
            [new RegistryAction(RegistryHiveName.CurrentUser, @"Software\Example", id, RegistryOperation.Set, RegistryValue.From(RegistryValueType.Dword, 1))]);

    public HardwareSnapshot Capture() => Hardware;
    public RegistryState Read(RegistryAction action)
    {
        BeforeRead?.Invoke(action);
        return new RegistryState(true, Values.GetValueOrDefault(action.ValueName));
    }

    public void Write(RegistryAction action, RegistryState state)
    {
        Events.Add("write:" + action.ValueName);
        BeforeWrite?.Invoke(action);
        if (state.Value is null)
            Values.Remove(action.ValueName);
        else
            Values[action.ValueName] = state.Value;
    }

    public RestorePoint Ensure()
    {
        Events.Add("restore-point");
        if (PointFailure is not null)
            throw PointFailure;
        return new RestorePoint(47, false);
    }

    public Guid GetActiveScheme() => Guid.Empty;
    public void SetActiveScheme(Guid scheme) => throw new NotSupportedException();
    public ServiceStartup? GetStartup(string name) => null;
    public void SetStartup(string name, ServiceStartup startup) => throw new NotSupportedException();
    public void Info(string message) => Messages.Add(message);
    public void Warning(string message) => Messages.Add(message);
    public void Error(string message) => Messages.Add(message);
    public void Dispose() => _directory.Delete(recursive: true);
}
