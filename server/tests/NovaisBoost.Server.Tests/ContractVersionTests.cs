using NovaisBoost.Core;

namespace NovaisBoost.Server.Tests;

public sealed class ContractVersionTests
{
    [Fact]
    public void ServerUsesTheSharedCurrentContractVersion()
    {
        Assert.Equal(RunReport.CurrentSchemaVersion, ContractVersion.Current);
    }
}
