using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NovaisBoost.App.Tests;

public sealed class LabIngestScriptTests
{
    private sealed record Fixture(string Root, string LabRoot, string EvidencePath, string TweaksRoot, string ResultPath,
        string TweakPath, string DecisionPath);

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    private static string? PowerShell() => (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
        .Select(folder => Path.Combine(folder, OperatingSystem.IsWindows() ? "pwsh.exe" : "pwsh")).FirstOrDefault(File.Exists);

    private static void RunPowerShellTestScript(string scriptName)
    {
        var pwsh = PowerShell();
        if (pwsh is null) return;
        var scriptPath = Path.Combine(Root(), "scripts", "tests", scriptName);
        var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in new[] { "-NoProfile", "-File", scriptPath }) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(60_000), $"{scriptName} timed out.\n{output}");
        Assert.True(process.ExitCode == 0, output);
    }

    [Fact]
    public void BetaAnalysisPowerShellTestsPass() => RunPowerShellTestScript("beta-analise.tests.ps1");

    [Fact]
    public void BetaLabIngestPowerShellTestsPass() => RunPowerShellTestScript("lab-ingest-beta.tests.ps1");

    private static Fixture CreateFixture(int worseRounds = 0, bool corrupt = false)
    {
        var temp = Path.Combine(Path.GetTempPath(), "novais-lab-ingest-" + Guid.NewGuid().ToString("N"));
        var lab = Path.Combine(temp, "lab", "fake", "2026-12-06");
        var tweaks = Path.Combine(temp, "tweaks");
        var docs = Path.Combine(temp, "docs");
        Directory.CreateDirectory(lab);
        Directory.CreateDirectory(tweaks);
        Directory.CreateDirectory(docs);
        var result = Path.Combine(lab, "resultado.json");
        var tweak = Path.Combine(tweaks, "test-tweak.json");

        if (corrupt)
            File.WriteAllText(result, "{ not valid json");
        else
        {
            var evidence = new
            {
                schemaVersion = 1,
                kitId = "lab",
                evidenceId = "P-03",
                createdAt = "2026-12-06T12:00:00.0000000+00:00",
                status = "validated",
                machine = new { id = "fake-lab", manufacturer = "Fixture", model = "VM" },
                validation = new
                {
                    operatorConfirmed = true,
                    ciPassed = true,
                    ciRunUrl = "https://github.com/Victor-Novais/novais-boost/actions/runs/123",
                    hardwareClasses = new[] { "cpu-gpu-fixture" }
                },
                plans = new[] { "plan-cs2.json" },
                monitorRuns = new[] { new { side = "before" }, new { side = "after" } },
                tweakResults = new[]
                {
                    new { tweakId = "test-tweak", classes = new[] { new { classId = "cpu-gpu-fixture", n = 3, ci95 = new { low = 1.0, high = 2.0 }, worseRounds } } }
                }
            };
            File.WriteAllText(result, JsonSerializer.Serialize(evidence));
        }

        var tweakJson = """
            {
              "id": "test-tweak", "name": "Test tweak", "description": "test.description", "category": "Test",
              "level": "competitive", "evidence": "documented", "risk": "Low", "requiresReboot": false,
              "source": "https://example.com/official", "compat": { "hardware": [], "antiCheat": [], "os": { "windows": ["win10", "win11"] } },
              "actions": [{ "type": "registry", "hive": "currentUser", "path": "Software\\NOVAIS\\Test", "valueName": "Enabled", "operation": "set", "expected": { "kind": "dword", "value": 1 } }]
            }
            """;
        File.WriteAllText(tweak, tweakJson);
        var auditEvidence = Path.Combine(docs, "audit-evidence.json");
        File.WriteAllText(auditEvidence, "{\"mutation\":{\"score\":83.25,\"source\":\"CI\",\"date\":\"2026-12-06\"}}");
        var decisions = Path.Combine(docs, "DECISOES.md");
        File.WriteAllText(decisions, "# Decisões\n");
        return new Fixture(temp, Path.Combine(temp, "lab"), auditEvidence, tweaks, result, tweak, decisions);
    }

    private static void AddPendingVmApplicationTest(Fixture fixture, bool dirtyRevert = false)
    {
        var vmDirectory = Path.Combine(fixture.LabRoot, "vm", "2026-12-07");
        var reportDirectory = Path.Combine(vmDirectory, "application-test");
        Directory.CreateDirectory(reportDirectory);
        var reportPath = Path.Combine(reportDirectory, "report.json");
        var markdownPath = Path.Combine(reportDirectory, "report.md");
        var htmlPath = Path.Combine(reportDirectory, "report.html");
        var results = new[]
        {
            new { scope = "individual", tweakId = "test-tweak-a", name = "Test A", applyStatus = "appliedVerified", readVerified = true, revertedClean = true },
            new { scope = "individual", tweakId = "test-tweak-b", name = "Test B", applyStatus = "appliedVerified", readVerified = true, revertedClean = !dirtyRevert }
        };
        File.WriteAllText(reportPath, JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            applicationTest = new { complete = true, catalogAdjustments = 2, individualResultsKnown = 2, individuallyRevertedClean = 2, results },
            runReport = new
            {
                identification = new { }, hardwareAndSystem = new { }, diagnosisBefore = new { }, plan = new { }, protection = new { },
                tweakResults = new { }, repairs = new { }, diagnosisAfter = new { }, measurement = new { }, errorsAndWarnings = new { },
                testerOpinion = new { }, consent = new { }
            }
        }));
        File.WriteAllText(markdownPath, "# application-test");
        File.WriteAllText(htmlPath, "<!doctype html>");
        static string Hash(string path) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

        var result = new
        {
            schemaVersion = 1,
            kitId = "vm",
            evidenceId = "P-01",
            createdAt = "2026-12-07T12:00:00.0000000+00:00",
            status = "pending-user-validation",
            machine = new { manufacturer = "Microsoft Corporation", model = "Virtual Machine", osBuild = "26200" },
            applicationTest = new
            {
                schemaVersion = 1,
                status = "passed",
                vmDetected = true,
                complete = true,
                totalAdjustments = 2,
                individualResultsKnown = 2,
                individuallyRevertedClean = 2,
                files = new
                {
                    json = new { path = "application-test/report.json", sha256 = Hash(reportPath) },
                    markdown = new { path = "application-test/report.md", sha256 = Hash(markdownPath) },
                    html = new { path = "application-test/report.html", sha256 = Hash(htmlPath) }
                }
            },
            steps = Array.Empty<object>()
        };
        File.WriteAllText(Path.Combine(vmDirectory, "resultado.json"), JsonSerializer.Serialize(result));
    }

    private static (JsonDocument Evidence, string Output) Run(Fixture fixture, bool whatIf = false)
    {
        var pwsh = PowerShell();
        if (pwsh is null) throw new InvalidOperationException("pwsh indisponível");
        var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in new[]
        {
            "-NoProfile", "-File", Path.Combine(Root(), "scripts", "lab-ingest.ps1"),
            "-LabRoot", fixture.LabRoot, "-EvidencePath", fixture.EvidencePath, "-TweaksRoot", fixture.TweaksRoot,
            "-DecisionPath", fixture.DecisionPath, "-Confirm:$false"
        }) info.ArgumentList.Add(argument);
        if (whatIf) info.ArgumentList.Add("-WhatIf");
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(30_000));
        Assert.True(process.ExitCode == 0, output);
        return (JsonDocument.Parse(File.ReadAllText(fixture.EvidencePath)), output);
    }

    private static string RunValidateOnly(Fixture fixture)
    {
        var pwsh = PowerShell();
        if (pwsh is null) throw new InvalidOperationException("pwsh indisponível");
        var info = new ProcessStartInfo(pwsh) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in new[]
        {
            "-NoProfile", "-File", Path.Combine(Root(), "scripts", "lab-ingest.ps1"),
            "-LabRoot", fixture.LabRoot, "-EvidencePath", fixture.EvidencePath, "-TweaksRoot", fixture.TweaksRoot,
            "-DecisionPath", fixture.DecisionPath, "-ValidateOnly", "-Confirm:$false"
        }) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(30_000));
        Assert.True(process.ExitCode == 0, output);
        return output;
    }

    private static void SetInvalidField(Fixture fixture, string field, string jsonValue)
    {
        var root = JsonNode.Parse(File.ReadAllText(fixture.ResultPath))!.AsObject();
        var value = JsonNode.Parse(jsonValue);
        switch (field)
        {
            case "schemaVersion": root["schemaVersion"] = value; break;
            case "evidenceId": root["evidenceId"] = value; break;
            case "kitId": root["kitId"] = value; break;
            case "createdAt": root["createdAt"] = value; break;
            case "status": root["status"] = value; break;
            case "operatorConfirmed": root["validation"]!["operatorConfirmed"] = value; break;
            case "ciPassed": root["validation"]!["ciPassed"] = value; break;
            case "ciRunUrl": root["validation"]!["ciRunUrl"] = value; break;
            case "machine": root["machine"] = value; break;
            case "sampleCount": root["tweakResults"]![0]!["classes"]![0]!["n"] = value; break;
            default: throw new ArgumentOutOfRangeException(nameof(field), field, "Unknown schema field.");
        }
        File.WriteAllText(fixture.ResultPath, root.ToJsonString());
    }

    public static IEnumerable<object[]> InvalidLabEvidenceCases()
    {
        var invalidValues = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["schemaVersion"] = ["null", "0", "2", "1.5", "\"1\"", "false", "[]", "{}"],
            ["evidenceId"] = ["\"P-02\"", "\"p-03\"", "\"P-03 \"", "\"\"", "null", "3", "[]", "{}"],
            ["kitId"] = ["\"vm\"", "\"games\"", "\"Lab\"", "\"\"", "null", "false", "[]", "{}"],
            ["createdAt"] = ["\"not-a-date\"", "\"2026-02-30T12:00:00Z\"", "\"999999\"", "\"\"", "null", "42", "[]", "{}"],
            ["status"] = ["\"pending\"", "\"Validated\"", "\"validated \"", "\"failed\"", "\"\"", "null", "0", "false"],
            ["operatorConfirmed"] = ["false", "null", "\"true\"", "1", "\"false\"", "[]", "{}", "0"],
            ["ciPassed"] = ["false", "null", "\"true\"", "1", "\"false\"", "[]", "{}", "0"],
            ["ciRunUrl"] = ["\"http://github.com/org/repo/actions/runs/123\"", "\"https://github.com.evil/org/repo/actions/runs/123\"", "\"https://evil.github.com/org/repo/actions/runs/123\"", "\"https://github.com/org/repo/actions/runs/123?x=1\"", "\"https://github.com/org/repo/actions/jobs/123\"", "\"\"", "null", "123"],
            ["machine"] = ["null", "\"\"", "0", "false", "[]", "\"fixture\"", "{\"id\":\"\"}", "{\"id\":null}"],
            ["sampleCount"] = ["null", "0", "1", "2", "-1", "\"bad\"", "[]", "{}"]
        };
        foreach (var (field, values) in invalidValues)
        foreach (var value in values)
            yield return new object[] { field, value };
    }

    [Fact]
    public void LabIngestAcceptsGoodEvidencePreservesMutationAndPromotesWithBackup()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            var run = Run(fixture);
            using var evidence = run.Evidence;
            Assert.Contains("Resultados aceitos: 1", run.Output, StringComparison.Ordinal);
            Assert.Equal(83.25, evidence.RootElement.GetProperty("mutation").GetProperty("score").GetDouble());
            Assert.True(evidence.RootElement.TryGetProperty("labEvidence", out var labEvidence), evidence.RootElement.ToString());
            Assert.True(labEvidence.TryGetProperty("P-03", out var p03), evidence.RootElement.ToString() + Environment.NewLine + run.Output);
            Assert.Equal("validated", p03.GetProperty("status").GetString());
            Assert.Equal("measured", JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("evidence").GetString());
            Assert.Single(Directory.GetDirectories(Path.Combine(fixture.LabRoot, "ingest-backups")));
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestCountsCleanVmApplicationTestsForA11AndA13BeforeFullP01Validation()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            AddPendingVmApplicationTest(fixture);

            var run = Run(fixture);
            using var evidence = run.Evidence;
            var ingest = evidence.RootElement.GetProperty("labIngest");
            var applicationTest = ingest.GetProperty("applicationTest");
            Assert.Equal(1, applicationTest.GetProperty("validRuns").GetInt32());
            Assert.Equal(2, applicationTest.GetProperty("totalAdjustments").GetInt32());
            Assert.Equal(2, applicationTest.GetProperty("individualResultsKnown").GetInt32());
            Assert.Equal(2, applicationTest.GetProperty("individuallyRevertedClean").GetInt32());
            Assert.Equal(1, ingest.GetProperty("areas").GetProperty("A11").GetProperty("vmApplicationTestRuns").GetInt32());
            Assert.Equal(1, ingest.GetProperty("areas").GetProperty("A13").GetProperty("vmApplicationTestRuns").GetInt32());
            Assert.Equal(0, ingest.GetProperty("areas").GetProperty("A13").GetProperty("physicalPcRuns").GetInt32());
            Assert.False(evidence.RootElement.GetProperty("labEvidence").TryGetProperty("P-01", out _));
            Assert.Contains("A13", run.Output, StringComparison.Ordinal);
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestDoesNotCountApplicationReportWithDirtyReversion()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            AddPendingVmApplicationTest(fixture, dirtyRevert: true);

            var run = Run(fixture);
            using var evidence = run.Evidence;
            Assert.Equal(0, evidence.RootElement.GetProperty("labIngest").GetProperty("applicationTest")
                .GetProperty("validRuns").GetInt32());
            Assert.Equal(0, evidence.RootElement.GetProperty("labIngest").GetProperty("areas")
                .GetProperty("A11").GetProperty("vmApplicationTestRuns").GetInt32());
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestDoesNotCountApplicationReportWhenArchivedMarkdownHashChanges()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            AddPendingVmApplicationTest(fixture);
            File.AppendAllText(Path.Combine(fixture.LabRoot, "vm", "2026-12-07", "application-test", "report.md"), "tampered");

            var run = Run(fixture);
            using var evidence = run.Evidence;
            var applicationTest = evidence.RootElement.GetProperty("labIngest").GetProperty("applicationTest");
            Assert.Equal(0, applicationTest.GetProperty("validRuns").GetInt32());
            Assert.Contains("Hash do relatório markdown mudou", applicationTest.GetProperty("rejectedRuns")[0].GetProperty("reason").GetString(), StringComparison.Ordinal);
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestDoesNotPromoteAnyTweakWithWorseRounds()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture(worseRounds: 1);
        try
        {
            var run = Run(fixture);
            using var evidence = run.Evidence;
            Assert.Contains("Resultados aceitos: 1", run.Output, StringComparison.Ordinal);
            Assert.Equal("documented", JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("evidence").GetString());
            var tweak = JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement;
            Assert.True(tweak.GetProperty("individualOnly").GetBoolean());
            var outcome = evidence.RootElement.GetProperty("labIngest").GetProperty("tweakOutcomes")[0];
            Assert.False(outcome.GetProperty("promoted").GetBoolean());
            Assert.True(outcome.GetProperty("individualOnly").GetBoolean());
            var decision = File.ReadAllText(fixture.DecisionPath);
            Assert.Contains("lab-demotion:", decision, StringComparison.Ordinal);
            Assert.Contains("test-tweak ficou com individualOnly = true", decision, StringComparison.Ordinal);
            Assert.Contains("cpu-gpu-fixture", decision, StringComparison.Ordinal);
            Assert.Single(Directory.GetFiles(Path.Combine(fixture.LabRoot, "ingest-backups"), "DECISOES.md", SearchOption.AllDirectories));
            Assert.Single(Directory.GetFiles(Path.Combine(fixture.LabRoot, "ingest-backups"), "test-tweak.json", SearchOption.AllDirectories));
            Assert.Single(Directory.GetFiles(Path.Combine(fixture.LabRoot, "ingest-backups"), "audit-evidence.json", SearchOption.AllDirectories));
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestDemotesOnAnyWorseClassEvenWhenAnotherClassHasPositiveResults()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            using (var result = JsonDocument.Parse(File.ReadAllText(fixture.ResultPath)))
            {
                var root = JsonNode.Parse(result.RootElement.GetRawText())!;
                root["tweakResults"]![0]!["classes"]!.AsArray().Add(JsonNode.Parse(
                    "{\"classId\":\"weak-class\",\"n\":3,\"ci95\":{\"low\":-0.2,\"high\":0.1},\"worseRounds\":1}"));
                File.WriteAllText(fixture.ResultPath, root.ToJsonString());
            }

            var run = Run(fixture);
            using var evidence = run.Evidence;
            Assert.Equal("documented", JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("evidence").GetString());
            Assert.True(JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("individualOnly").GetBoolean());
            Assert.Equal(1, evidence.RootElement.GetProperty("labIngest").GetProperty("demoted").GetInt32());
            Assert.Equal(0, evidence.RootElement.GetProperty("labIngest").GetProperty("promoted").GetInt32());
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestDoesNotPromoteOneTweakWhenAnotherAcceptedResultForItIsWorse()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            using (var result = JsonDocument.Parse(File.ReadAllText(fixture.ResultPath)))
            {
                var root = JsonNode.Parse(result.RootElement.GetRawText())!;
                root["tweakResults"]!.AsArray().Add(JsonNode.Parse(
                    "{\"tweakId\":\"test-tweak\",\"classes\":[{\"classId\":\"worse-class\",\"n\":3,\"ci95\":{\"low\":-0.2,\"high\":0.1},\"worseRounds\":1}]}"));
                File.WriteAllText(fixture.ResultPath, root.ToJsonString());
            }

            var run = Run(fixture);
            using var evidence = run.Evidence;
            var tweak = JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement;
            var outcomes = evidence.RootElement.GetProperty("labIngest").GetProperty("tweakOutcomes");

            Assert.Equal("documented", tweak.GetProperty("evidence").GetString());
            Assert.True(tweak.GetProperty("individualOnly").GetBoolean());
            Assert.Equal(2, outcomes.GetArrayLength());
            Assert.All(outcomes.EnumerateArray(), outcome =>
            {
                Assert.False(outcome.GetProperty("promoted").GetBoolean());
                Assert.True(outcome.GetProperty("individualOnly").GetBoolean());
            });
            Assert.Equal(0, evidence.RootElement.GetProperty("labIngest").GetProperty("promoted").GetInt32());
            Assert.Equal(0, evidence.RootElement.GetProperty("measuredTweaks").GetArrayLength());
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestDoesNotDuplicateDemotionDecisionForTheSameEvidenceHashAndTweak()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture(worseRounds: 1);
        try
        {
            Run(fixture).Evidence.Dispose();
            var firstDecision = File.ReadAllText(fixture.DecisionPath);
            Run(fixture).Evidence.Dispose();
            var secondDecision = File.ReadAllText(fixture.DecisionPath);

            const string markerStart = "<!-- lab-demotion:";
            Assert.Equal(1, secondDecision.Split(markerStart, StringSplitOptions.None).Length - 1);
            Assert.Equal(firstDecision, secondDecision);
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestWhatIfDoesNotEditCatalogEvidenceOrDecisionWhenAClassIsWorse()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture(worseRounds: 1);
        try
        {
            var catalogBefore = File.ReadAllBytes(fixture.TweakPath);
            var evidenceBefore = File.ReadAllBytes(fixture.EvidencePath);
            var decisionsBefore = File.ReadAllBytes(fixture.DecisionPath);

            var run = Run(fixture, whatIf: true);
            using var evidence = run.Evidence;

            Assert.Contains("What if:", run.Output, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(catalogBefore, File.ReadAllBytes(fixture.TweakPath));
            Assert.Equal(evidenceBefore, File.ReadAllBytes(fixture.EvidencePath));
            Assert.Equal(decisionsBefore, File.ReadAllBytes(fixture.DecisionPath));
            Assert.False(Directory.Exists(Path.Combine(fixture.LabRoot, "ingest-backups")));
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestRejectsCorruptJsonAndDoesNotCreatePxxEvidence()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture(corrupt: true);
        try
        {
            var run = Run(fixture);
            using var evidence = run.Evidence;
            Assert.Contains("Resultados aceitos: 0; rejeitados: 1", run.Output, StringComparison.Ordinal);
            Assert.Equal(1, evidence.RootElement.GetProperty("labIngest").GetProperty("rejected").GetInt32());
            Assert.False(evidence.RootElement.GetProperty("labEvidence").TryGetProperty("P-03", out _));
            Assert.Equal("documented", JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("evidence").GetString());
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Theory]
    [MemberData(nameof(InvalidLabEvidenceCases))]
    public void LabIngestValidateOnlyRejectsMalformedSchemaValues(string field, string jsonValue)
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            SetInvalidField(fixture, field, jsonValue);

            var output = RunValidateOnly(fixture);

            Assert.Contains("Resultados aceitos: 0; rejeitados: 1", output, StringComparison.Ordinal);
            Assert.True(output.Contains("ValidateOnly:", StringComparison.Ordinal) &&
                output.Contains("audit-evidence", StringComparison.Ordinal), output);
            Assert.Equal("documented", JsonDocument.Parse(File.ReadAllText(fixture.TweakPath)).RootElement.GetProperty("evidence").GetString());
            Assert.False(Directory.Exists(Path.Combine(fixture.LabRoot, "ingest-backups")));
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }

    [Fact]
    public void LabIngestKeepsTheHistoryOfValidatedRunsAndIndexesTheNewestResult()
    {
        if (PowerShell() is null) return;
        var fixture = CreateFixture();
        try
        {
            var secondResult = Path.Combine(fixture.LabRoot, "second-machine", "2026-12-07", "resultado.json");
            Directory.CreateDirectory(Path.GetDirectoryName(secondResult)!);
            using var json = JsonDocument.Parse(File.ReadAllText(fixture.ResultPath));
            var second = JsonNode.Parse(json.RootElement.GetRawText())!;
            second["machine"]!["id"] = "second-lab";
            second["createdAt"] = "2026-12-07T12:00:00.0000000+00:00";
            File.WriteAllText(secondResult, second.ToJsonString());

            var run = Run(fixture);
            using var evidence = run.Evidence;
            var p03 = evidence.RootElement.GetProperty("labEvidence").GetProperty("P-03");
            Assert.Equal("second-machine/2026-12-07/resultado.json", p03.GetProperty("path").GetString()!.Replace('\\', '/'));
            Assert.Equal(2, p03.GetProperty("results").GetArrayLength());
            using var secondDocument = JsonDocument.Parse(File.ReadAllText(secondResult));
            Assert.Equal("second-lab", secondDocument.RootElement.GetProperty("machine").GetProperty("id").GetString());
        }
        finally { Directory.Delete(fixture.Root, recursive: true); }
    }
}
