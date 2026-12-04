using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

/// <summary>F31: the release scripts run for real against fake executables in a temporary folder; nothing is downloaded or published.</summary>
public sealed class ReleaseScriptsTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("novais-release-");

    public void Dispose() => _directory.Delete(recursive: true);

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    private static string? Pwsh()
    {
        var folders = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator);
        return folders.Select(folder => Path.Combine(folder, "pwsh.exe")).FirstOrDefault(File.Exists);
    }

    private static (int Code, string Output) Run(string pwsh, params string[] arguments)
    {
        var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-NonInteractive");
        foreach (var argument in arguments)
            info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        Assert.True(process.WaitForExit(120_000), "script timed out");
        return (process.ExitCode, output.Result + error.Result);
    }

    private string Package()
    {
        var folder = Path.Combine(_directory.FullName, "in");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "NOVAIS boost.exe"), "exe fixture");
        File.WriteAllText(Path.Combine(folder, "NOVAIS boost GUI.exe"), "gui fixture");
        return folder;
    }

    private (int Code, string Output) Generate(string pwsh, string output, params string[] extra) =>
        Run(pwsh, [.. new[] { "-File", Path.Combine(Root(), "scripts", "release-assets.ps1"), "-Version", "v2.1.0", "-Directory", Package(), "-Output", output,
            "-Timestamp", "2026-12-04T00:00:00Z" }, .. extra]);

    [Fact]
    public void ReleaseAssetsAreConsistentWithEachOtherAndWithTheUpdater()
    {
        if (Pwsh() is not { } pwsh)
            return;
        var output = Path.Combine(_directory.FullName, "out");
        var assets = Path.Combine(Root(), "src", "NovaisBoost.App", "obj", "project.assets.json");
        var (code, text) = Generate(pwsh, output, "-Assets", assets);
        Assert.True(code == 0, text);

        var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(_directory.FullName, "in", "NOVAIS boost.exe"))));
        var manifest = Updates.Parse(File.ReadAllText(Path.Combine(output, "latest.json")));
        Assert.Equal(("2.1.0", hash), (manifest.Version, manifest.Sha256));
        Assert.Equal("https://github.com/Victor-Novais/novais-boost/releases/download/v2.1.0/NOVAIS.boost.exe", manifest.Url);
        // Installed versions reject unknown fields, so latest.json keeps exactly the fields they know.
        using (var latest = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "latest.json"))))
            Assert.Equal(["notes", "sha256", "url", "version"], latest.RootElement.EnumerateObject().Select(item => item.Name).Order(StringComparer.Ordinal));
        var gui = Updates.Parse(File.ReadAllText(Path.Combine(output, "latest-gui.json")));
        Assert.EndsWith("/NOVAIS.boost.GUI.exe", gui.Url, StringComparison.Ordinal);

        var sums = File.ReadAllText(Path.Combine(output, "SHA256SUMS.txt"));
        Assert.Contains($"{hash}  NOVAIS.boost.exe", sums, StringComparison.Ordinal);
        Assert.Equal(2, sums.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);

        var installer = File.ReadAllText(Path.Combine(output, "winget", "NOVAIS.boost.installer.yaml"));
        Assert.Contains($"InstallerSha256: {hash}", installer, StringComparison.Ordinal);
        Assert.Contains("InstallerType: portable", installer, StringComparison.Ordinal);
        Assert.Contains("PackageVersion: 2.1.0", File.ReadAllText(Path.Combine(output, "winget", "NOVAIS.boost.yaml")), StringComparison.Ordinal);
        Assert.Contains("License: Proprietary", File.ReadAllText(Path.Combine(output, "winget", "NOVAIS.boost.locale.pt-BR.yaml")), StringComparison.Ordinal);
        using var scoop = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "scoop", "novais-boost.json")));
        Assert.Equal(hash.ToLowerInvariant(), scoop.RootElement.GetProperty("hash").GetString());

        using var sbom = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "sbom.cdx.json")));
        Assert.Equal("CycloneDX", sbom.RootElement.GetProperty("bomFormat").GetString());
        var components = sbom.RootElement.GetProperty("components").EnumerateArray().Select(item => item.GetProperty("name").GetString()).ToArray();
        Assert.Contains("PresentMon", components);
        Assert.Contains("Spectre.Console", components);
    }

    [Fact]
    public void ReleaseAssetsAreReproducibleAndRejectBadInput()
    {
        if (Pwsh() is not { } pwsh)
            return;
        var first = Path.Combine(_directory.FullName, "one");
        var second = Path.Combine(_directory.FullName, "two");
        Assert.Equal(0, Generate(pwsh, first).Code);
        Assert.Equal(0, Generate(pwsh, second).Code);
        foreach (var file in Directory.GetFiles(first, "*", SearchOption.AllDirectories))
            Assert.Equal(File.ReadAllText(file), File.ReadAllText(Path.Combine(second, Path.GetRelativePath(first, file))));

        Assert.NotEqual(0, Run(pwsh, "-File", Path.Combine(Root(), "scripts", "release-assets.ps1"), "-Version", "abc", "-Directory", Package(), "-Output", first).Code);
        Assert.NotEqual(0, Generate(pwsh, first, "-DownloadBaseUrl", "http://insecure.example.org").Code);
    }

    private string SignedReleaseScript(string name, string manifestVersion, string manifestHashOverride, string signature, string manifestUrl)
    {
        var bytes = "release exe"u8.ToArray();
        var hash = manifestHashOverride.Length > 0 ? manifestHashOverride : Convert.ToHexString(SHA256.HashData(bytes));
        var root = Path.Combine(_directory.FullName, name);
        Directory.CreateDirectory(root);
        var script = Path.Combine(root, "run.ps1");
        File.WriteAllText(script, $$"""
            . '{{Path.Combine(Root(), "scripts", "release-install.ps1")}}'
            $download = {
                param($Url, $File)
                if ($Url -like '*latest.json') { '{"version":"{{manifestVersion}}","url":"https://github.com/x/NOVAIS.boost.exe","sha256":"{{hash}}"}' | Set-Content -LiteralPath $File }
                else { [IO.File]::WriteAllBytes($File, [byte[]]({{string.Join(",", bytes)}})) }
            }
            $signature = { param($File) [pscustomobject]@{ Status = '{{signature}}' } }
            $result = Get-SignedRelease -Version '2.1.0' -ManifestUrl '{{manifestUrl}}' -Destination '{{Path.Combine(root, "work")}}' -Download $download -Signature $signature
            if ($result) { 'OK:' + (Get-ChildItem -LiteralPath $result -Name) } else { 'NULL' }
            """);
        return script;
    }

    [Theory]
    [InlineData("good", "2.1.0", "", "Valid", "https://example.org/latest.json", "OK:NOVAIS boost.exe")]
    [InlineData("old", "2.0.0", "", "Valid", "https://example.org/latest.json", "NULL")]
    [InlineData("hash", "2.1.0", "0000000000000000000000000000000000000000000000000000000000000000", "Valid", "https://example.org/latest.json", "NULL")]
    [InlineData("unsigned", "2.1.0", "", "NotSigned", "https://example.org/latest.json", "NULL")]
    [InlineData("tampered", "2.1.0", "", "HashMismatch", "https://example.org/latest.json", "NULL")]
    [InlineData("http", "2.1.0", "", "Valid", "http://example.org/latest.json", "NULL")]
    public void InstallerOnlyAcceptsAReleaseWhoseVersionHashAndSignatureAllMatch(string name, string version, string hash, string signature, string url, string expected)
    {
        if (Pwsh() is not { } pwsh)
            return;
        var (code, output) = Run(pwsh, "-File", SignedReleaseScript(name, version, hash, signature, url));
        Assert.True(code == 0, output);
        Assert.Equal(expected, output.Trim());
    }

    [Fact]
    public void SigningReadsTheSecretFromTheEnvironmentAndSkipsWithoutIt()
    {
        var build = File.ReadAllText(Path.Combine(Root(), "scripts", "build.ps1"));
        Assert.Contains("PfxBase64Variable", build, StringComparison.Ordinal);
        Assert.Contains("GetEnvironmentVariable($PfxBase64Variable)", build, StringComparison.Ordinal);
        Assert.Contains("build sem assinatura", build, StringComparison.Ordinal);
        Assert.Contains("RequireSigning", build, StringComparison.Ordinal);
        Assert.Contains("Remove-Item -LiteralPath $pfxPath", build, StringComparison.Ordinal);
        Assert.Contains("*.pfx", File.ReadAllText(Path.Combine(Root(), ".gitignore")), StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(Root(), "*.pfx", SearchOption.TopDirectoryOnly));
    }

    [Fact]
    public void ReputationCountsMaliciousAndSuspiciousEnginesAndSkipsWithoutAKey()
    {
        if (Pwsh() is not { } pwsh)
            return;
        var script = Path.Combine(Root(), "scripts", "reputation.ps1");
        const string json = """{"data":{"attributes":{"last_analysis_stats":{"malicious":1,"suspicious":2,"harmless":60}}}}""";
        var (code, output) = Run(pwsh, "-Command", $". '{script}' -File x; Get-DetectionCount '{json}'");
        Assert.True(code == 0, output);
        Assert.Equal("3", output.Trim());

        var withoutKey = Path.Combine(_directory.FullName, "exe.bin");
        File.WriteAllText(withoutKey, "x");
        Assert.Equal(0, Run(pwsh, "-File", script, "-File", withoutKey, "-ApiKeyVariable", "NOVAIS_TEST_NO_SUCH_KEY").Code);
    }

    [Fact]
    public void ReleaseWorkflowOnlyPublishesTaggedSignedBuildsAndKeepsSecretsOutOfTheFile()
    {
        var workflow = File.ReadAllText(Path.Combine(Root(), ".github", "workflows", "release.yml"));
        Assert.Contains("tags: ['v*']", workflow, StringComparison.Ordinal);
        Assert.Contains("if: github.ref_type == 'tag'", workflow, StringComparison.Ordinal);
        Assert.Contains("Get-AuthenticodeSignature", workflow, StringComparison.Ordinal);
        Assert.Contains("--draft", workflow, StringComparison.Ordinal);
        Assert.Contains("${{ secrets.SIGNING_PFX_BASE64 }}", workflow, StringComparison.Ordinal);
        Assert.DoesNotContain("MII", workflow, StringComparison.Ordinal); // no inline PFX/base64
    }

    [Fact]
    public void BuildIsDeterministic()
    {
        var props = File.ReadAllText(Path.Combine(Root(), "Directory.Build.props"));
        Assert.Contains("<Deterministic>true</Deterministic>", props, StringComparison.Ordinal);
        Assert.Contains("ContinuousIntegrationBuild", props, StringComparison.Ordinal);
    }
}
