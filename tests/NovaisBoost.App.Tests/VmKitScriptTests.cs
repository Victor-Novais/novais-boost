using System.Diagnostics;

namespace NovaisBoost.App.Tests;

public sealed class VmKitScriptTests
{
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    private static string? PowerShell()
    {
        var executable = OperatingSystem.IsWindows() ? "pwsh.exe" : "pwsh";
        return (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator)
            .Select(folder => Path.Combine(folder, executable))
            .FirstOrDefault(File.Exists);
    }

    [Fact]
    public void VmKitWhatIfAcceptsFakeVmAndDoesNotCreateEvidenceOrRunSteps()
    {
        var pwsh = PowerShell();
        if (pwsh is null || !OperatingSystem.IsWindows()) return;

        var root = Root();
        var output = Path.Combine(Path.GetTempPath(), "novais-vm-kit-" + Guid.NewGuid().ToString("N"));
        try
        {
            var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var argument in new[]
            {
                "-NoProfile", "-File", Path.Combine(root, "scripts", "kit-vm.ps1"), "-WhatIf",
                "-VmFingerprintForTest", "VMware Virtual Machine", "-IUnderstandThisIsAVm", "-ResultsDirectory", output
            }) info.ArgumentList.Add(argument);

            using var process = Process.Start(info)!;
            var text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            Assert.True(process.WaitForExit(30_000));
            Assert.Equal(0, process.ExitCode);
            Assert.Contains("WhatIf", text, StringComparison.Ordinal);
            Assert.Contains("--teste-aplicacao --confirmar --json", text, StringComparison.Ordinal);
            Assert.DoesNotContain("reproducible-build-1", text, StringComparison.Ordinal);
            Assert.False(Directory.Exists(output));
        }
        finally
        {
            if (Directory.Exists(output)) Directory.Delete(output, recursive: true);
        }
    }

    [Fact]
    public void VmKitRejectsFakeFingerprintWithoutWhatIf()
    {
        var pwsh = PowerShell();
        if (pwsh is null || !OperatingSystem.IsWindows()) return;

        var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in new[]
        {
            "-NoProfile", "-File", Path.Combine(Root(), "scripts", "kit-vm.ps1"),
            "-VmFingerprintForTest", "VMware Virtual Machine", "-IUnderstandThisIsAVm"
        }) info.ArgumentList.Add(argument);

        using var process = Process.Start(info)!;
        var text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(30_000));
        Assert.NotEqual(0, process.ExitCode);
        Assert.Contains("-WhatIf", text, StringComparison.Ordinal);
    }

    [Fact]
    public void VmDamageBacksUpBeforeMutationAndDoesNotDisableDefenderOrPagingFile()
    {
        var script = File.ReadAllText(Path.Combine(Root(), "scripts", "vm-damage.ps1"));
        var guard = script.IndexOf("if (-not $isVm)", StringComparison.Ordinal);
        var consent = script.IndexOf("if (-not $IUnderstandThisIsAVm)", StringComparison.Ordinal);
        var shouldProcess = script.IndexOf("$PSCmdlet.ShouldProcess", StringComparison.Ordinal);
        var backup = script.IndexOf("bcdedit.exe /export", StringComparison.Ordinal);
        var firstMutation = script.IndexOf("bcdedit /set", StringComparison.Ordinal);

        Assert.True(guard >= 0 && consent > guard && shouldProcess > consent && backup > shouldProcess && firstMutation > backup,
            "VM, consent, ShouldProcess, and durable backup must precede the first guest mutation.");
        Assert.DoesNotContain("AutomaticManagedPagefile", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Remove-CimInstance", script, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DisableAntiSpyware", script, StringComparison.OrdinalIgnoreCase);
    }
}
