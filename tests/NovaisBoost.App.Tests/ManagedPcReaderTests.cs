using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class ManagedPcReaderTests
{
    [Fact]
    public void IntuneEnrollmentMakesThePcReadOnlyAndIsLogged()
    {
        using var fixture = new MenuFixture();
        var managed = ManagedPcReader.Read(new Source { Mdm = [new(1, "MS DM Server")] }, fixture);
        Assert.True(managed.IsManaged);
        Assert.Equal(1, managed.MdmEnrollments);
        Assert.Contains(fixture.Messages, message => message.Contains("PC gerenciado", StringComparison.Ordinal));
    }

    [Fact]
    public void DomainAndEntraAreReadIndependently()
    {
        using var fixture = new MenuFixture();
        var managed = ManagedPcReader.Read(new Source { Domain = true, Entra = ["tenant"] }, fixture);
        Assert.True(managed.DomainJoined);
        Assert.True(managed.EntraJoined);
        Assert.Equal(0, managed.MdmEnrollments);
    }

    [Fact]
    public void ReadFailureIsLoggedAndDoesNotBlockThePc()
    {
        using var fixture = new MenuFixture();
        var managed = ManagedPcReader.Read(new Source { Failure = new UnauthorizedAccessException("denied") }, fixture);
        Assert.False(managed.IsManaged);
        Assert.True(managed.ReadFailed);
        Assert.Contains(fixture.Messages, message => message.Contains("denied", StringComparison.Ordinal));
    }

    [Fact]
    public void ManagedPcBlocksEveryTweakBeforeAnyWriteOrBackup()
    {
        using var fixture = new MenuFixture();
        var tweak = MenuFixture.Tweak("safe", "Ajuste seguro");
        var managed = new ManagedPc(false, false, 1);
        var app = fixture.Create([tweak], optimizationPolicy: _ => managed.BlockReason,
            configure: runtime => runtime with { ManagedPcSource = new Source { Mdm = [new(1, "MS DM Server")] } });
        Assert.True(app.ManagedPc.IsManaged);
        Assert.Equal(managed.BlockReason, app.Engine.CheckCompatibility(tweak));
        Assert.Throws<InvalidOperationException>(() => app.Engine.Apply(tweak, dryRun: false));
        Assert.Empty(fixture.Events);
        Assert.Null(app.Snapshots.GetActive());
        Assert.Contains(managed.BlockReason!, ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "2\n0\n0\n", width: 400));
    }

    [Fact]
    public void FixtureWithoutASourceIsNotManaged()
    {
        using var fixture = new MenuFixture();
        Assert.False(fixture.Create([]).ManagedPc.IsManaged);
    }

    private sealed class Source : IManagedPcSource
    {
        public bool Domain { get; init; }
        public IReadOnlyList<string> Entra { get; init; } = [];
        public IReadOnlyList<MdmEnrollment> Mdm { get; init; } = [];
        public Exception? Failure { get; init; }

        public bool DomainJoined() => Failure is null ? Domain : throw Failure;
        public IReadOnlyList<string> EntraJoins() => Entra;
        public IReadOnlyList<MdmEnrollment> Enrollments() => Mdm;
    }
}
