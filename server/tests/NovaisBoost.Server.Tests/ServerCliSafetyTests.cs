using NovaisBoost.Server.Cli;

namespace NovaisBoost.Server.Tests;

public sealed class ServerCliSafetyTests
{
    [Fact]
    public async Task SeedDemoIsRefusedInProductionBeforeConnectingToDatabase()
    {
        using var output = new StringWriter();

        var exitCode = await ServerCli.RunAsync(["seed-demo"], "Production", null, null, output);

        Assert.Equal(2, exitCode);
        Assert.Contains("recusado em Production", output.ToString(), StringComparison.Ordinal);
    }
}
