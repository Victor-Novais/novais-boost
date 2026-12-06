using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;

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
            Assert.Contains("**✓ ok** · Atribuição a processo/rede em pelo menos 80% das fixtures", report, StringComparison.Ordinal);
            Assert.Contains("**✓ ok** · Monitor, VRR e modo de apresentação diagnosticados (DS-01 a DS-03)", report, StringComparison.Ordinal);
            Assert.Contains("105 regras (mínimo 85)", report, StringComparison.Ordinal);
            Assert.Contains("14/14 telas embutidas", report, StringComparison.Ordinal);
            Assert.Contains("placeholders divergentes=0", report, StringComparison.Ordinal);
            Assert.Contains("162 entradas, 162 IDs únicos, 0 sem estado/fonte válido", report, StringComparison.Ordinal);
            Assert.DoesNotContain("verificação desconhecida", report, StringComparison.Ordinal);
            Assert.DoesNotContain("✗ falta** · Cada regra com teste", report, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(output);
        }
    }

    [Fact]
    public void QuickAuditRejectsFakeLabFileEvenWhenEvidenceIndexClaimsValidated()
    {
        var pwsh = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator).Select(folder => Path.Combine(folder, "pwsh.exe")).FirstOrDefault(File.Exists);
        if (pwsh is null) return;
        var temp = Path.Combine(Path.GetTempPath(), "novais-audit-lab-" + Guid.NewGuid().ToString("N"));
        var lab = Path.Combine(temp, "lab");
        var resultPath = Path.Combine(lab, "vm", "fixture", "resultado.json");
        var evidencePath = Path.Combine(temp, "audit-evidence.json");
        var output = Path.Combine(temp, "audit.md");
        Directory.CreateDirectory(Path.GetDirectoryName(resultPath)!);
        try
        {
            File.WriteAllText(resultPath, JsonSerializer.Serialize(new
            {
                schemaVersion = 1, kitId = "vm", evidenceId = "P-01", createdAt = "2026-12-06T12:00:00Z", status = "validated",
                machine = new { manufacturer = "fake", model = "fixture" },
                validation = new { operatorConfirmed = true, ciPassed = true, ciRunUrl = "https://github.com/a/b/actions/runs/1" }
            }));
            var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(resultPath)));
            File.WriteAllText(evidencePath, JsonSerializer.Serialize(new
            {
                labEvidence = new { P_01 = new { status = "validated", path = "vm/fixture/resultado.json", sha256 = hash } }
            }).Replace("P_01", "P-01", StringComparison.Ordinal));

            var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var argument in new[]
            {
                "-NoProfile", "-File", Path.Combine(Root(), "scripts", "audit.ps1"), "-Quick", "-Output", output,
                "-LabRoot", lab, "-EvidencePath", evidencePath
            }) info.ArgumentList.Add(argument);
            using var process = Process.Start(info)!;
            var text = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
            Assert.True(process.WaitForExit(120_000));
            Assert.True(process.ExitCode == 0, text);
            var report = File.ReadAllText(output);
            Assert.Contains("P-01: Etapas P-01 ausentes ou sem status passed", report, StringComparison.Ordinal);
            Assert.DoesNotContain("P-01: resultado validado", report, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        }
    }
}
