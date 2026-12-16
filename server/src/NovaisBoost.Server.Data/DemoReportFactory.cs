using NovaisBoost.Core;

namespace NovaisBoost.Server.Data;

public static class DemoReportFactory
{
    public static RunReport Create(Guid installationId, DateTimeOffset now)
    {
        if (installationId == Guid.Empty)
        {
            throw new ArgumentException("Installation ID must not be empty.", nameof(installationId));
        }
        var pcName = "NOVAIS Demo PC";
        var beforeProblem = new RunReportProblem("SY-01", "Memória disponível", "Fixture sintética.", "Sem ação necessária.", Severity.Info);
        return new RunReport
        {
            SchemaVersion = RunReport.CurrentSchemaVersion,
            Identification = new RunReportIdentification(
                pcName, installationId, "0.1.0-demo", now.ToUniversalTime(), TimeSpan.FromMinutes(2),
                RunReportMode.Apply, TweakLevel.Safe, "CS2", "demo"),
            HardwareAndSystem = new RunReportHardwareSystem(
                "AMD Ryzen 7 7800X3D", [new RunReportGpu("NVIDIA GeForce RTX 4070", "demo")], 32, 6_000, 2, "EXPO",
                [], [], FormFactor.Desktop, false, "Windows 11", "26100", "Demo", "x64", []),
            DiagnosisBefore = new RunReportDiagnosis(80, [beforeProblem], [], [], [], []),
            Plan = new RunReportPlan([new RunReportPlannedTweak("demo-mode", "Ajuste de demonstração")], []),
            Protection = new RunReportProtection(true, null, "demo-backup", 1),
            TweakResults = [new RunReportTweakResult("Ajuste de demonstração", new TweakOutcome("demo-mode", TweakOutcomeStatus.AppliedVerified), false)],
            Repairs = new RunReportRepairs([]),
            DiagnosisAfter = new RunReportDiagnosis(90, [], [], [beforeProblem], [], []),
            Measurement = new RunReportMeasurement(null, new RunReportAbMeasurement(
                "CS2", 5, 200, 205, 120, 124, 2.5, 2.4, 1.5,
                new RunReportConfidenceInterval(0.5, 2.5, 95), 1.2)),
            ErrorsAndWarnings = new RunReportErrorsAndWarnings([], [], [new RunReportStageDuration("demo", TimeSpan.FromSeconds(2))]),
            TesterOpinion = new RunReportTesterOpinion(5, "Relatório sintético."),
            Consent = new RunReportConsent(true, ["hardware", "results"], now.ToUniversalTime(), null)
        };
    }
}
