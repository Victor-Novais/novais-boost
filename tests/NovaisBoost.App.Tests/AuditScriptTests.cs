using System.Diagnostics;

namespace NovaisBoost.App.Tests;

public sealed class AuditScriptTests
{
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    [Fact]
    public void QuickAuditCoversAll26AreasWithAnEvidenceLineForEachCriterion()
    {
        var pwsh = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Select(folder => Path.Combine(folder, "pwsh.exe")).FirstOrDefault(File.Exists);
        if (pwsh is null)
            return;
        var output = Path.Combine(Path.GetTempPath(), "novais-audit-" + Guid.NewGuid().ToString("N") + ".md");
        try
        {
            var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var argument in new[] { "-NoProfile", "-File", Path.Combine(Root(), "scripts", "audit.ps1"), "-Quick", "-Output", output })
                info.ArgumentList.Add(argument);
            using var process = Process.Start(info)!;
            var text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            Assert.True(process.WaitForExit(120_000));
            Assert.True(process.ExitCode == 0, text);
            var report = File.ReadAllText(output);
            for (var number = 1; number <= 26; number++)
                Assert.Contains($"### A{number:00} ·", report, StringComparison.Ordinal);
            Assert.Contains("## O que mais destrava", report, StringComparison.Ordinal);
            Assert.Contains("**✓ ok** · Zero textos fixos visíveis (teste)", report, StringComparison.Ordinal);
            Assert.DoesNotContain("verificação desconhecida", report, StringComparison.Ordinal);
            Assert.DoesNotContain("✗ falta** · Cada regra com teste", report, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(output);
        }
    }
}
