namespace NovaisBoost.Core;

/// <summary>A stable, versioned record of one diagnostic, optimization, repair, and optional A/B run.</summary>
public sealed record RunReport
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public required RunReportIdentification Identification { get; init; }
    public required RunReportHardwareSystem HardwareAndSystem { get; init; }
    public required RunReportDiagnosis DiagnosisBefore { get; init; }
    public required RunReportPlan Plan { get; init; }
    public required RunReportProtection Protection { get; init; }
    public IReadOnlyList<RunReportTweakResult> TweakResults { get; init; } = [];
    public required RunReportRepairs Repairs { get; init; }
    public required RunReportDiagnosis DiagnosisAfter { get; init; }
    public required RunReportMeasurement Measurement { get; init; }
    public required RunReportErrorsAndWarnings ErrorsAndWarnings { get; init; }
    public required RunReportTesterOpinion TesterOpinion { get; init; }
    public required RunReportConsent Consent { get; init; }
}

public enum RunReportMode { Simulation, Apply }

public sealed record RunReportIdentification(
    string? PcName,
    Guid? InstallationId,
    string AppVersion,
    DateTimeOffset StartedAt,
    TimeSpan Duration,
    RunReportMode Mode,
    TweakLevel? SelectedLevel,
    string? Game,
    string? Profile);

public sealed record RunReportHardwareSystem(
    string? Cpu,
    IReadOnlyList<RunReportGpu> Gpus,
    double? RamGigabytes,
    int? RamMegatransfersPerSecond,
    int? MemoryChannels,
    string? MemoryProfile,
    IReadOnlyList<string> StorageDevices,
    IReadOnlyList<RunReportDisplay> Displays,
    FormFactor? FormFactor,
    bool? OnBattery,
    string? WindowsVersion,
    string? WindowsBuild,
    string? WindowsEdition,
    string? Architecture,
    IReadOnlyList<string> AntiCheatsDetected);

public sealed record RunReportGpu(string Model, string? DriverVersion);

public sealed record RunReportDisplay(string? Name, int? CurrentRefreshRate, int? MaximumRefreshRate);

public sealed record RunReportDiagnosis(
    int? HealthScore,
    IReadOnlyList<RunReportProblem> Problems,
    IReadOnlyList<RunReportMetric> KeyMetrics,
    IReadOnlyList<RunReportProblem> ResolvedProblems,
    IReadOnlyList<RunReportProblem> ContinuingProblems,
    IReadOnlyList<RunReportProblem> NewProblems);

public sealed record RunReportProblem(
    string Id,
    string Title,
    string Detail,
    string Action,
    Severity Severity,
    double? EstimatedCost = null);

public sealed record RunReportMetric(string Id, string Name, double? Value, string? Unit, string? Status = null);

public sealed record RunReportPlan(
    IReadOnlyList<RunReportPlannedTweak> Included,
    IReadOnlyList<RunReportPlannedTweak> Excluded);

public sealed record RunReportPlannedTweak(
    string Id,
    string Name,
    TweakOutcomeReason? ExclusionReason = null,
    string? ReasonDetail = null);

public sealed record RunReportProtection(
    bool? RestorePointCreated,
    string? RestorePointSkipReason,
    string? BackupId,
    int? SavedValueCount);

public sealed record RunReportTweakResult(string Name, TweakOutcome Outcome, bool RequiresRestart);

public sealed record RunReportRepairs(IReadOnlyList<RunReportRepairResult> Results);

public sealed record RunReportRepairResult(string Id, string Name, string Status, string? Error = null);

public sealed record RunReportMeasurement(string? NotMeasuredReason, RunReportAbMeasurement? AbTest = null);

public sealed record RunReportAbMeasurement(
    string Game,
    int Rounds,
    double? AverageFpsBefore,
    double? AverageFpsAfter,
    double? OnePercentLowFpsBefore,
    double? OnePercentLowFpsAfter,
    double? LatencyMsBefore,
    double? LatencyMsAfter,
    double? GainIndex,
    RunReportConfidenceInterval? GainIndexConfidenceInterval,
    double? CoefficientOfVariationPercent);

public sealed record RunReportConfidenceInterval(double LowerBound, double UpperBound, double ConfidencePercent);

public sealed record RunReportErrorsAndWarnings(
    IReadOnlyList<RunReportError> Errors,
    IReadOnlyList<string> Warnings,
    IReadOnlyList<RunReportStageDuration> StageDurations);

public sealed record RunReportError(string Stage, string Message, string? Type = null);

public sealed record RunReportStageDuration(string Stage, TimeSpan Duration);

public sealed record RunReportTesterOpinion(int? Rating, string? Comment);

public sealed record RunReportConsent(
    bool? UserConsentGiven,
    IReadOnlyList<string> DataSent,
    DateTimeOffset? SentAt,
    string? PayloadSha256);
