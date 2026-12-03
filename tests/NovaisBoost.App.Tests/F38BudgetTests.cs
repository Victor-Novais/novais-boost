using System.Text.Json;
using NovaisBoost.App.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class F38BudgetTests
{
    [Fact]
    public void TelemetryHostBudgetFitsTheDeclaredMonitorBudget()
    {
        Assert.True(TelemetryHost.MonitorBudget.Cpu.TotalMilliseconds <= 1000);
        Assert.True(TelemetryHost.MonitorBudget.Wall.TotalMilliseconds <= 1000);
    }

    [Fact]
    public void BudgetFileDeclaresEveryF38Limit()
    {
        var path = FindRepositoryFile("data/budgets.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;

        foreach (var property in new[] { "guardianIdleCpuPercent", "guardianPrivateMemoryMb", "monitorCpuPercent", "diagnosticP95Seconds", "doctorSeconds", "menuStartupSeconds", "packageGrowthPercent" })
            Assert.True(root.TryGetProperty(property, out var value) && value.GetDouble() > 0, property);
    }

    [Fact]
    public void BenchmarkProjectTargetsCoreOnly()
    {
        var project = File.ReadAllText(FindRepositoryFile("benchmarks/NovaisBoost.Benchmarks.csproj"));
        Assert.Contains("BenchmarkDotNet", project, StringComparison.Ordinal);
        Assert.Contains("NovaisBoost.Core", project, StringComparison.Ordinal);
        Assert.DoesNotContain("NovaisBoost.App", project, StringComparison.Ordinal);
    }

    private static string FindRepositoryFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
                return candidate;
            directory = directory.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
