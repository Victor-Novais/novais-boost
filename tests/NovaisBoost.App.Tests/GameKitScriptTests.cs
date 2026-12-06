using System.Diagnostics;

namespace NovaisBoost.App.Tests;

public sealed class GameKitScriptTests
{
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    [Fact]
    public void GameKitFindsFakeGameInWhatIfWithoutStartingAppOrCreatingEvidence()
    {
        if (!OperatingSystem.IsWindows()) return;
        var pwsh = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Select(folder => Path.Combine(folder, "pwsh.exe")).FirstOrDefault(File.Exists);
        if (pwsh is null) return;

        var temp = Path.Combine(Path.GetTempPath(), "novais-game-kit-" + Guid.NewGuid().ToString("N"));
        var gameRoot = Path.Combine(temp, "games");
        var gameFolder = Path.Combine(gameRoot, "Counter-Strike Global Offensive");
        var output = Path.Combine(temp, "results");
        Directory.CreateDirectory(gameFolder);
        File.WriteAllText(Path.Combine(gameFolder, "cs2.exe"), "fake game executable");
        try
        {
            var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var argument in new[]
            {
                "-NoProfile", "-File", Path.Combine(Root(), "scripts", "kit-jogos.ps1"), "-WhatIf",
                "-ExePath", Path.Combine(temp, "missing-app.exe"), "-GameRoots", gameRoot, "-GameIds", "cs2", "-ResultsRoot", output
            }) info.ArgumentList.Add(argument);

            using var process = Process.Start(info)!;
            var text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            Assert.True(process.WaitForExit(30_000));
            Assert.Equal(0, process.ExitCode);
            Assert.Contains("NUNCA use a conta principal", text, StringComparison.Ordinal);
            Assert.Contains("cs2", text, StringComparison.Ordinal);
            Assert.Contains("WhatIf", text, StringComparison.Ordinal);
            Assert.False(Directory.Exists(output));
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        }
    }

    [Fact]
    public void GameKitRequiresNamedDedicatedAccountAndRejectsActiveSnapshotBeforeApply()
    {
        var script = File.ReadAllText(Path.Combine(Root(), "scripts", "kit-jogos.ps1"));
        var accountGuard = script.IndexOf("if (-not $TestAccountName", StringComparison.Ordinal);
        var activeGuard = script.IndexOf("A conta de teste tem um snapshot NOVAIS ativo", StringComparison.Ordinal);
        var apply = script.IndexOf("--jogo $game.id --confirmar --json", StringComparison.Ordinal);
        Assert.True(accountGuard >= 0 && activeGuard > accountGuard && apply > activeGuard);
        Assert.Contains("--reverter-tudo --confirmar", script, StringComparison.Ordinal);
        Assert.Contains("Start-Process -FilePath $ExePath", script, StringComparison.Ordinal);
        Assert.Contains("matchesByteForByte", script, StringComparison.Ordinal);
    }

    [Fact]
    public void GameKitCopiesPresetFilesBeforeApplyAndRevertsInFinally()
    {
        var script = File.ReadAllText(Path.Combine(Root(), "scripts", "kit-jogos.ps1"));
        var copy = script.IndexOf("[IO.File]::WriteAllBytes($backupFile, $bytes)", StringComparison.Ordinal);
        var apply = script.IndexOf("--jogo $game.id --confirmar --json", StringComparison.Ordinal);
        var finallyBlock = script.IndexOf("finally {", apply, StringComparison.Ordinal);
        var revert = script.IndexOf("--reverter-tudo --confirmar", finallyBlock, StringComparison.Ordinal);
        Assert.True(copy >= 0 && apply > copy && finallyBlock > apply && revert > finallyBlock);
        Assert.Contains("Get-FileHash", script, StringComparison.Ordinal);
        Assert.Contains("Test-BytesIdentical $originalBytes $actualBytes", script, StringComparison.Ordinal);
    }
}
