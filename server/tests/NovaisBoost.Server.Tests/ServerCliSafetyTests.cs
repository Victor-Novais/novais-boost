using NovaisBoost.Server.Cli;

namespace NovaisBoost.Server.Tests;

public sealed class ServerCliSafetyTests
{
    [Theory]
    [InlineData("")]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("help")]
    public async Task HelpCommandsPrintUsageWithoutConnecting(string command)
    {
        using var output = new StringWriter();
        string[] args = command.Length == 0 ? [] : [command];

        var exitCode = await ServerCli.RunAsync(args, "Development", null, null, output);

        Assert.Equal(0, exitCode);
        Assert.Contains("novais-server admin create", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("novais-server session start", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("novais-server session stop", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("novais-server health ready", output.ToString(), StringComparison.Ordinal);
        Assert.Contains("novais-server seed-demo", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvalidCommandPrintsUsageWithoutConnecting()
    {
        using var output = new StringWriter();

        var exitCode = await ServerCli.RunAsync(["unknown"], "Development", "unused", null, output);

        Assert.Equal(2, exitCode);
        Assert.Contains("novais-server admin create", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ValidCommandWithoutConnectionStringFailsClearly()
    {
        using var output = new StringWriter();

        var exitCode = await ServerCli.RunAsync(["export", "audit"], "Development", "  ", null, output);

        Assert.Equal(2, exitCode);
        Assert.Contains("ConnectionStrings:Database não está configurada", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SeedDemoIsRefusedInProductionBeforeConnectingToDatabase()
    {
        using var output = new StringWriter();

        var exitCode = await ServerCli.RunAsync(["seed-demo"], "Production", null, null, output);

        Assert.Equal(2, exitCode);
        Assert.Contains("recusado em Production", output.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("10001")]
    [InlineData("invalid")]
    public async Task DemoSeedCountMustBeWithinTheSupportedRange(string count)
    {
        using var output = new StringWriter();

        var exitCode = await ServerCli.RunAsync(["seed-demo", "--count", count], "Development", null, null, output);

        Assert.Equal(2, exitCode);
        Assert.Contains("inteiro entre 1 e 10000", output.ToString(), StringComparison.Ordinal);
    }
}
