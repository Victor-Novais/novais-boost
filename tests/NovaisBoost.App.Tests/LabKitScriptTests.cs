using System.Diagnostics;

namespace NovaisBoost.App.Tests;

public sealed class LabKitScriptTests
{
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    [Fact]
    public void LabKitWhatIfListsMissingToolsAndDoesNotRunOrWrite()
    {
        if (!OperatingSystem.IsWindows()) return;
        var pwsh = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Select(folder => Path.Combine(folder, "pwsh.exe")).FirstOrDefault(File.Exists);
        if (pwsh is null) return;

        var root = Root();
        var output = Path.Combine(Path.GetTempPath(), "novais-lab-kit-" + Guid.NewGuid().ToString("N"));
        try
        {
            var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var argument in new[]
            {
                "-NoProfile", "-File", Path.Combine(root, "scripts", "kit-lab.ps1"), "-WhatIf", "-MachineId", "fake-lab",
                "-ExePath", Path.Combine(output, "missing.exe"), "-ResultsRoot", output, "-ScenarioIds", "cs2-demo",
                "-Groups", "CPU,Jogos"
            }) info.ArgumentList.Add(argument);

            using var process = Process.Start(info)!;
            var text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            Assert.True(process.WaitForExit(30_000));
            Assert.Equal(0, process.ExitCode);
            Assert.Contains("LatencyMon", text, StringComparison.Ordinal);
            Assert.Contains("CapFrameX", text, StringComparison.Ordinal);
            Assert.Contains("nenhum processo foi iniciado", text, StringComparison.Ordinal);
            Assert.False(Directory.Exists(output));
        }
        finally
        {
            if (Directory.Exists(output)) Directory.Delete(output, recursive: true);
        }
    }

    [Fact]
    public void LabKitRejectsUnknownScenarioBeforeCreatingOutput()
    {
        var script = File.ReadAllText(Path.Combine(Root(), "scripts", "kit-lab.ps1"));
        Assert.Contains("data/bench-scenarios.json", script, StringComparison.Ordinal);
        Assert.Contains("Cenário(s) desconhecido(s)", script, StringComparison.Ordinal);
        Assert.Contains("pending-user-validation", script, StringComparison.Ordinal);
        Assert.Contains("samples = $null", script, StringComparison.Ordinal);
    }

    [Fact]
    public void LabKitRequiresExplicitLabConsentAndKeepsAppReadOnlyPlan()
    {
        var script = File.ReadAllText(Path.Combine(Root(), "scripts", "kit-lab.ps1"));
        var consent = script.IndexOf("if (-not $IUnderstandThisIsALab)", StringComparison.Ordinal);
        var command = script.IndexOf("--laboratorio $scenarioId --grupo $group", StringComparison.Ordinal);
        Assert.True(consent >= 0 && command > consent);
        Assert.Contains("--monitor --segundos", script, StringComparison.Ordinal);
        Assert.Contains("não use conta principal", script, StringComparison.Ordinal);
    }
}
