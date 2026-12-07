using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class ManagedPcTests
{
    [Fact]
    public void PersonalPcHasNoBlock()
    {
        Assert.False(ManagedPc.NotManaged.IsManaged);
        Assert.Null(ManagedPc.NotManaged.BlockReason);
        Assert.Empty(ManagedPc.NotManaged.Sources);
    }

    [Theory]
    [InlineData(true, false, 0, "managed.domain")]
    [InlineData(false, true, 0, "managed.entra")]
    [InlineData(false, false, 2, "managed.mdm")]
    public void EachManagementSourceBlocksAndIsNamed(bool domain, bool entra, int mdm, string sourceKey)
    {
        var pc = new ManagedPc(domain, entra, mdm);
        Assert.True(pc.IsManaged);
        Assert.Equal(Strings.T(sourceKey), Assert.Single(pc.Sources));
        Assert.Contains(Strings.T(sourceKey), pc.BlockReason, StringComparison.Ordinal);
    }

    [Fact]
    public void OnlyActiveEnrollmentsWithAProviderCount()
    {
        Assert.Equal(1, ManagedPc.ActiveEnrollments(
        [
            new(1, "MS DM Server"), new(0, "MS DM Server"), new(1, null), new(1, " "), new(null, "Provider")
        ]));
        Assert.Equal(0, ManagedPc.ActiveEnrollments([]));
    }

    [Fact]
    public void EnrollmentsWindowsCreatesOnPersonalPcsDoNotMakeThePcManaged()
    {
        // A personal Windows 11 PC (no domain, no Entra, no Intune) lists these three providers under Enrollments.
        MdmEnrollment[] personal = [new(1, "Local Authority"), new(1, "Deploy Authority"), new(1, " cloud authority "), new(1, null)];
        Assert.Equal(0, ManagedPc.ActiveEnrollments(personal));
        Assert.False(new ManagedPc(false, false, ManagedPc.ActiveEnrollments(personal)).IsManaged);
        Assert.Equal(1, ManagedPc.ActiveEnrollments([.. personal, new(1, "MS DM Server")]));
    }
}
