using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using NovaisBoost.Core;

namespace NovaisBoost.Server.Data;

public sealed record ProjectedRun(
    RunRecord Run,
    IReadOnlyList<RunTweakRecord> Tweaks,
    IReadOnlyList<RunProblemRecord> Problems,
    IReadOnlyList<RunRepairRecord> Repairs,
    IReadOnlyList<RunErrorRecord> Errors,
    IReadOnlyList<RunMetricRecord> Metrics);

/// <summary>Projects a validated, already-redacted report without touching a clock, database, or process state.</summary>
public static class RunReportProjector
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static ProjectedRun Project(Guid runId, Guid reportId, Guid installationId, RunReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (runId == Guid.Empty || reportId == Guid.Empty || installationId == Guid.Empty)
        {
            throw new ArgumentException("Run, report, and installation IDs must be assigned by the caller.");
        }

        var hardware = report.HardwareAndSystem;
        var cpuVendor = ClassifyCpu(hardware.Cpu);
        var gpu = hardware.Gpus.Count == 0 ? null : hardware.Gpus[0].Model;
        var gpuVendor = ClassifyGpu(gpu);
        var measurement = report.Measurement.AbTest;
        var outcomeCoverage = TweakOutcomeCoverage.Calculate(
            report.Plan.Included.Select(tweak => tweak.Id),
            report.TweakResults.Select(result => result.Outcome));
        var run = new RunRecord
        {
            Id = runId,
            ReportId = reportId,
            InstallationId = installationId,
            StartedAt = report.Identification.StartedAt.ToUniversalTime(),
            DurationMs = checked((long)report.Identification.Duration.TotalMilliseconds),
            Mode = Camel(report.Identification.Mode),
            Level = report.Identification.SelectedLevel is { } level ? Camel(level) : null,
            Game = report.Identification.Game,
            Profile = report.Identification.Profile,
            AppVersion = report.Identification.AppVersion,
            WindowsVersion = hardware.WindowsVersion,
            WindowsBuild = hardware.WindowsBuild,
            WindowsEdition = hardware.WindowsEdition,
            Cpu = hardware.Cpu,
            CpuVendor = cpuVendor,
            Gpu = hardware.Gpus.Count == 0 ? null : string.Join(", ", hardware.Gpus.Select(item => item.Model)),
            GpuVendor = gpuVendor,
            RamGb = hardware.RamGigabytes,
            RamMts = hardware.RamMegatransfersPerSecond,
            IsNotebook = hardware.FormFactor switch
            {
                FormFactor.Desktop => false,
                FormFactor.Laptop => true,
                _ => null
            },
            OnBattery = hardware.OnBattery,
            HealthBefore = report.DiagnosisBefore.HealthScore,
            HealthAfter = report.DiagnosisAfter.HealthScore,
            GainIndex = measurement?.GainIndex,
            GainCiLow = measurement?.GainIndexConfidenceInterval?.LowerBound,
            GainCiHigh = measurement?.GainIndexConfidenceInterval?.UpperBound,
            GainCv = measurement?.CoefficientOfVariationPercent,
            OpinionRating = report.TesterOpinion.Rating,
            OpinionComment = report.TesterOpinion.Comment,
            RestorePointCreated = report.Protection.RestorePointCreated,
            BackupId = report.Protection.BackupId,
            Complete = outcomeCoverage.ExecutionComplete
        };

        var tweakNames = new Dictionary<string, string>(StringComparer.Ordinal);
        var tweaks = new List<RunTweakRecord>();
        AddPlannedTweaks(report.Plan.Included, planned: true);
        AddPlannedTweaks(report.Plan.Excluded, planned: false);
        foreach (var result in report.TweakResults)
        {
            if (!tweakNames.ContainsKey(result.Outcome.TweakId))
            {
                tweaks.Add(ProjectTweak(result.Outcome.TweakId, result.Name, planned: true, result));
            }
        }

        var problems = ProjectProblems(runId, report);
        var repairs = report.Repairs.Results.Select(repair => new RunRepairRecord
        {
            RunId = runId,
            RepairId = repair.Id,
            Status = repair.Status,
            Error = repair.Error
        }).ToArray();
        var errors = report.ErrorsAndWarnings.Errors.Select(error => new RunErrorRecord
        {
            RunId = runId,
            Stage = error.Stage,
            Type = error.Type,
            Message = error.Message,
            Signature = Signature(error.Stage, error.Type, error.Message)
        }).ToArray();
        var metrics = ProjectMetrics(runId, report);
        return new ProjectedRun(run, tweaks, problems, repairs, errors, metrics);

        void AddPlannedTweaks(IReadOnlyList<RunReportPlannedTweak> plannedTweaks, bool planned)
        {
            foreach (var plannedTweak in plannedTweaks)
            {
                tweakNames[plannedTweak.Id] = plannedTweak.Name;
                var result = report.TweakResults.FirstOrDefault(item => item.Outcome.TweakId == plannedTweak.Id);
                if (result is not null)
                {
                    tweaks.Add(ProjectTweak(plannedTweak.Id, plannedTweak.Name, planned, result, plannedTweak));
                }
                else
                {
                    tweaks.Add(new RunTweakRecord
                    {
                        RunId = runId,
                        TweakId = plannedTweak.Id,
                        Name = plannedTweak.Name,
                        Planned = planned,
                        Status = planned ? "pending" : "skipped",
                        Reason = plannedTweak.ExclusionReason is { } reason ? Camel(reason) : null,
                        ReasonDetail = plannedTweak.ReasonDetail
                    });
                }
            }
        }

        RunTweakRecord ProjectTweak(
            string tweakId,
            string name,
            bool planned,
            RunReportTweakResult result,
            RunReportPlannedTweak? plannedTweak = null)
        {
            var outcome = result.Outcome;
            return new RunTweakRecord
            {
                RunId = runId,
                TweakId = tweakId,
                Name = name,
                Planned = planned,
                Status = Camel(outcome.Status),
                Reason = outcome.Reason is { } reason ? Camel(reason) : null,
                ReasonDetail = plannedTweak?.ReasonDetail,
                Error = outcome.Error,
                RequiresReboot = result.RequiresRestart,
                Values = outcome.Values is null ? null : JsonSerializer.Serialize(outcome.Values, JsonOptions)
            };
        }
    }

    public static string HardwareClass(string? cpu, string? gpu) => $"{ClassifyCpu(cpu)}/{ClassifyGpu(gpu)}";

    private static RunProblemRecord[] ProjectProblems(Guid runId, RunReport report)
    {
        var results = new List<RunProblemRecord>();
        foreach (var problem in report.DiagnosisBefore.Problems)
        {
            results.Add(Project(problem, phase: "before", state: "continuing"));
        }

        AddAfter(report.DiagnosisAfter.ResolvedProblems, "resolved");
        AddAfter(report.DiagnosisAfter.ContinuingProblems, "continuing");
        AddAfter(report.DiagnosisAfter.NewProblems, "new");

        var knownAfter = report.DiagnosisAfter.ResolvedProblems
            .Concat(report.DiagnosisAfter.ContinuingProblems)
            .Concat(report.DiagnosisAfter.NewProblems)
            .Select(problem => problem.Id)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var problem in report.DiagnosisAfter.Problems.Where(problem => !knownAfter.Contains(problem.Id)))
        {
            results.Add(Project(problem, phase: "after", state: "continuing"));
        }

        return results.ToArray();

        void AddAfter(IEnumerable<RunReportProblem> problems, string state)
        {
            foreach (var problem in problems)
            {
                results.Add(Project(problem, "after", state));
            }
        }

        RunProblemRecord Project(RunReportProblem problem, string phase, string state) => new()
        {
            RunId = runId,
            Phase = phase,
            RuleId = problem.Id,
            Severity = Camel(problem.Severity),
            Title = problem.Title,
            State = state
        };
    }

    private static RunMetricRecord[] ProjectMetrics(Guid runId, RunReport report)
    {
        var metrics = new List<RunMetricRecord>();
        Add(report.DiagnosisBefore.KeyMetrics, "before");
        Add(report.DiagnosisAfter.KeyMetrics, "after");
        foreach (var duration in report.ErrorsAndWarnings.StageDurations)
        {
            metrics.Add(new RunMetricRecord
            {
                RunId = runId,
                Phase = "duration",
                Key = $"stage:{duration.Stage}",
                Value = duration.Duration.TotalMilliseconds,
                Unit = "ms"
            });
        }

        return metrics.ToArray();

        void Add(IEnumerable<RunReportMetric> source, string phase)
        {
            foreach (var metric in source)
            {
                metrics.Add(new RunMetricRecord
                {
                    RunId = runId,
                    Phase = phase,
                    Key = metric.Id,
                    Value = metric.Value,
                    Unit = metric.Unit
                });
            }
        }
    }

    private static string ClassifyCpu(string? cpu)
    {
        if (ContainsAny(cpu, "intel", "core", "xeon", "pentium", "celeron")) return "intel";
        if (ContainsAny(cpu, "amd", "ryzen", "athlon", "epyc")) return "amd";
        if (ContainsAny(cpu, "qualcomm", "snapdragon")) return "qualcomm";
        return "other";
    }

    private static string ClassifyGpu(string? gpu)
    {
        if (ContainsAny(gpu, "nvidia", "geforce", "rtx", "gtx")) return "nvidia";
        if (ContainsAny(gpu, "amd", "radeon", " rx", "rx ")) return "amd";
        if (ContainsAny(gpu, "intel", "arc", "iris", "uhd")) return "intel";
        return "other";
    }

    private static bool ContainsAny(string? value, params string[] candidates) =>
        value is not null && candidates.Any(candidate => value.Contains(candidate, StringComparison.OrdinalIgnoreCase));

    private static string Signature(string stage, string? type, string message)
    {
        var input = Encoding.UTF8.GetBytes($"{stage}\n{type}\n{message}");
        return Convert.ToHexStringLower(SHA256.HashData(input));
    }

    private static string Camel<TEnum>(TEnum value) where TEnum : struct, Enum
    {
        var name = value.ToString();
        return name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];
    }
}
