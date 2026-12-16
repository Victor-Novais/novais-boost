using NovaisBoost.Core;
using System.Collections;

namespace NovaisBoost.Contracts.Tests;

public sealed class RunReportValidatorTests
{
    private static readonly System.Text.Json.JsonSerializerOptions WebJson =
        new(System.Text.Json.JsonSerializerDefaults.Web);

    [Fact]
    public void CurrentContractAndCompleteReportAreValid()
    {
        Assert.Equal(1, ContractVersion.Current);
        Assert.Empty(RunReportValidator.Validate(Report()));
    }

    [Fact]
    public void NullReportHasOneValueFreeError()
    {
        var error = Assert.Single(RunReportValidator.Validate(null));
        Assert.Equal("invalid_report", error.Code);
        Assert.Equal("$", error.Path);
        Assert.DoesNotContain("PC", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void UnsupportedSchemaIsReportedWithoutEchoingReportValues()
    {
        var errors = RunReportValidator.Validate(Report() with { SchemaVersion = 2 });

        Assert.Contains(errors, error => error.Code == "invalid_schema" && error.Path == "schemaVersion");
        Assert.DoesNotContain(errors, error => error.Message.Contains("private", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void MissingSectionsAndCollectionsAreReportedTogether()
    {
        var report = Report() with
        {
            Identification = null!,
            HardwareAndSystem = null!,
            DiagnosisBefore = null!,
            Plan = null!,
            Protection = null!,
            TweakResults = null!,
            Repairs = null!,
            DiagnosisAfter = null!,
            Measurement = null!,
            ErrorsAndWarnings = null!,
            TesterOpinion = null!,
            Consent = null!
        };

        var errors = RunReportValidator.Validate(report);

        Assert.Equal(12, errors.Count);
        Assert.All(errors, error => Assert.Equal("required_section_missing", error.Code));
    }

    [Fact]
    public void MissingNestedCollectionsAreReported()
    {
        var report = Report() with
        {
            HardwareAndSystem = Report().HardwareAndSystem with { Gpus = null!, Displays = null! },
            DiagnosisBefore = Report().DiagnosisBefore with { Problems = null! },
            Repairs = Report().Repairs with { Results = null! },
            ErrorsAndWarnings = Report().ErrorsAndWarnings with { Warnings = null! },
            Consent = Report().Consent with { DataSent = null! }
        };

        var errors = RunReportValidator.Validate(report);

        Assert.Contains(errors, error => error.Code == "required_section_missing" && error.Path == "hardwareAndSystem.gpus");
        Assert.Contains(errors, error => error.Code == "required_section_missing" && error.Path == "diagnosisBefore.problems");
        Assert.Contains(errors, error => error.Code == "required_section_missing" && error.Path == "repairs.results");
        Assert.Contains(errors, error => error.Code == "required_section_missing" && error.Path == "consent.dataSent");
    }

    [Fact]
    public void NullCollectionEntriesAreReported()
    {
        var report = Report() with
        {
            DiagnosisAfter = Report().DiagnosisAfter with { NewProblems = [null!] },
            TweakResults = [null!]
        };

        var errors = RunReportValidator.Validate(report);

        Assert.Contains(errors, error => error.Code == "invalid_report" && error.Path == "tweakResults");
        Assert.Contains(errors, error => error.Code == "invalid_report" && error.Path == "diagnosisAfter.newProblems");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("PC/host")]
    [InlineData(" A")]
    [InlineData("12345678901234567890123456789012345678901")]
    public void InvalidPcNamesAreRejected(string? name)
    {
        var errors = RunReportValidator.Validate(Report() with
        {
            Identification = Report().Identification with { PcName = name }
        });

        Assert.Contains(errors, error => error.Code == "invalid_pc_name");
        Assert.DoesNotContain(errors, error => error.Code == "consent_missing");
        Assert.Contains(errors, error => error.Path == "identification.pcName");
    }

    [Fact]
    public void UnicodePcNameAndFortyRuneBoundaryAreAccepted()
    {
        var valid = string.Concat(Enumerable.Repeat("\U00010400", 40));

        Assert.Empty(RunReportValidator.Validate(Report() with
        {
            Identification = Report().Identification with { PcName = valid }
        }));
    }

    [Fact]
    public void MissingInstallationIdAndConsentAreRejected()
    {
        var report = Report() with
        {
            Identification = Report().Identification with { InstallationId = Guid.Empty },
            Consent = Report().Consent with { UserConsentGiven = false }
        };

        var errors = RunReportValidator.Validate(report);

        Assert.Contains(errors, error => error.Code == "invalid_installation_id");
        Assert.Contains(errors, error => error.Code == "consent_missing");
    }

    [Fact]
    public void ImplausibleDatesAndDurationsAreRejected()
    {
        var report = Report() with
        {
            Identification = Report().Identification with
            {
                StartedAt = DateTimeOffset.UtcNow.AddYears(-2),
                Duration = TimeSpan.FromHours(25)
            },
            Consent = Report().Consent with { SentAt = DateTimeOffset.UtcNow.AddHours(1) }
        };

        var errors = RunReportValidator.Validate(report);

        Assert.Contains(errors, error => error.Code == "invalid_date" && error.Path == "identification.startedAt");
        Assert.Contains(errors, error => error.Code == "invalid_duration");
        Assert.Contains(errors, error => error.Code == "invalid_date" && error.Path == "consent.sentAt");
    }

    [Fact]
    public void DefaultAndFutureDatesAndNegativeDurationAreRejected()
    {
        var report = Report() with
        {
            Identification = Report().Identification with
            {
                StartedAt = default,
                Duration = TimeSpan.FromSeconds(-1)
            },
            Consent = Report().Consent with { SentAt = new DateTimeOffset() }
        };

        var errors = RunReportValidator.Validate(report);

        Assert.Contains(errors, error => error.Path == "identification.startedAt");
        Assert.Contains(errors, error => error.Code == "invalid_duration");
        Assert.Contains(errors, error => error.Path == "consent.sentAt");
    }

    [Fact]
    public void FutureRunStartIsRejected()
    {
        var report = Report() with
        {
            Identification = Report().Identification with { StartedAt = DateTimeOffset.UtcNow.AddHours(1) }
        };

        Assert.Contains(RunReportValidator.Validate(report), error =>
            error.Code == "invalid_date" && error.Path == "identification.startedAt");
    }

    [Fact]
    public void UnsupportedEnumValuesAreRejected()
    {
        var report = Report() with
        {
            Identification = Report().Identification with { Mode = (RunReportMode)99, SelectedLevel = (TweakLevel)99 },
            DiagnosisBefore = Report().DiagnosisBefore with
            {
                Problems = [new("bad", "Bad", "Detail", "Action", (Severity)99)]
            },
            TweakResults = [new("Bad", new("bad", (TweakOutcomeStatus)99, (TweakOutcomeReason)99), false)]
        };

        var errors = RunReportValidator.Validate(report);

        Assert.True(errors.Count(error => error.Code == "invalid_value") >= 4);
    }

    [Fact]
    public void FieldAndPayloadLimitsAreEnforcedAtTheirBoundaries()
    {
        var tooLongVersion = Report() with
        {
            Identification = Report().Identification with { AppVersion = new string('v', 65) }
        };
        var tooLongMessage = Report() with
        {
            ErrorsAndWarnings = Report().ErrorsAndWarnings with
            {
                Errors = [new("stage", new string('x', RunReportValidator.MaximumTextLength + 1))]
            }
        };
        var tooLarge = Report() with
        {
            ErrorsAndWarnings = Report().ErrorsAndWarnings with
            {
                Warnings = Enumerable.Repeat(new string('w', RunReportValidator.MaximumTextLength), 300).ToArray()
            }
        };

        Assert.Contains(RunReportValidator.Validate(tooLongVersion), error => error.Code == "field_too_large");
        Assert.Contains(RunReportValidator.Validate(tooLongMessage), error => error.Code == "field_too_large");
        Assert.Contains(RunReportValidator.Validate(tooLarge), error => error.Code == "payload_too_large");
        Assert.Equal(RunReportValidator.MaximumPayloadBytes, 1_048_576);
    }

    [Fact]
    public void JsonSerializerUsesStableWebNamesAndRejectsNullArgument()
    {
        var json = RunReportJson.Serialize(Report());

        Assert.Contains("\"schemaVersion\": 1", json, StringComparison.Ordinal);
        Assert.Contains("\"userConsentGiven\": true", json, StringComparison.Ordinal);
        Assert.Throws<ArgumentNullException>(() => RunReportJson.Serialize(null!));
    }

    [Fact]
    public void SerializationFailureIsReturnedAsAContractError()
    {
        var report = Report() with
        {
            ErrorsAndWarnings = Report().ErrorsAndWarnings with
            {
                Warnings = new ThrowingReadOnlyList<string>()
            }
        };

        var error = Assert.Single(RunReportValidator.Validate(report));

        Assert.Equal("invalid_report", error.Code);
        Assert.Equal("$", error.Path);
    }

    [Fact]
    public void CommunityAndErrorDtosSerializeWithTheirPublicContractFields()
    {
        var result = new CommunityResult("CPU", "GPU", 32, 6000, "26100", "2026-12", ["tweak"],
            "desktop", "game", "better", 2, 1, 0.5, 3.5, "1.2.3");
        var evidence = new CommunityEvidence("tweak", 5, 1.5, 0.5, 2.5, 1);
        var summary = new CommunityClassSummary("amd/nvidia", 5, [evidence]);
        var error = new ErrorReport("1.2.3", "26100", "test", "message", ["frame"], DateTimeOffset.UtcNow);
        var json = System.Text.Json.JsonSerializer.Serialize(new { result, evidence, summary, error }, WebJson);

        Assert.Contains("\"class\":\"amd/nvidia\"", json, StringComparison.Ordinal);
        Assert.Contains("\"worse\":1", json, StringComparison.Ordinal);
        Assert.Contains("\"stack\":[\"frame\"]", json, StringComparison.Ordinal);
    }

    [Fact]
    public void CoverageCalculationHandlesDuplicatesUnknownResultsAndEmptyPlans()
    {
        var partial = TweakOutcomeCoverage.Calculate(
            ["one", "one", "two"],
            [new("one", TweakOutcomeStatus.Failed), new("unplanned", TweakOutcomeStatus.AppliedVerified)]);
        var complete = TweakOutcomeCoverage.Calculate(["one"], [new("one", TweakOutcomeStatus.AlreadySet)]);
        var empty = TweakOutcomeCoverage.Calculate([], []);

        Assert.Equal(50, partial.ResultsKnownPercent);
        Assert.Equal(2, partial.PlannedAdjustments);
        Assert.Equal(1, partial.KnownResults);
        Assert.False(partial.ExecutionComplete);
        Assert.Equal(["two"], partial.MissingTweakIds);
        Assert.True(complete.ExecutionComplete);
        Assert.Equal(100, empty.ResultsKnownPercent);
        Assert.True(empty.ExecutionComplete);
    }

    private static RunReport Report() => new()
    {
        Identification = new("PC beta", Guid.NewGuid(), "1.2.3", DateTimeOffset.UtcNow.AddMinutes(-1),
            TimeSpan.FromSeconds(30), RunReportMode.Simulation, TweakLevel.Safe, null, null),
        HardwareAndSystem = new("CPU", [], null, null, null, null, [], [new("Monitor", 144, 240)], null, null,
            null, null, null, null, []),
        DiagnosisBefore = Diagnosis(),
        Plan = new([new("included", "Included")], [new("excluded", "Excluded", TweakOutcomeReason.Hardware, "reason")]),
        Protection = new(null, null, null, null),
        TweakResults = [new("tweak", new("tweak", TweakOutcomeStatus.AppliedVerified,
            Values: [new("target", "before", "expected", "after", true)]), false)],
        Repairs = new([new("repair", "Repair", "complete")]),
        DiagnosisAfter = Diagnosis(),
        Measurement = new("Não medido", new("game", 3, 100, 110, 50, 55, 3, 3.5, 0.1,
            new(0.01, 0.19, 95), 1.5)),
        ErrorsAndWarnings = new([], ["warning"], [new("stage", TimeSpan.FromSeconds(1))]),
        TesterOpinion = new(null, null),
        Consent = new(true, [], null, null)
    };

    private static RunReportDiagnosis Diagnosis() => new(null, [], [new("metric", "Metric", 1, "ms")], [], [], []);

    private sealed class ThrowingReadOnlyList<T> : IReadOnlyList<T>
    {
        public int Count => 1;
        public T this[int index] => throw new InvalidOperationException("Test serialization failure.");
        public IEnumerator<T> GetEnumerator() => throw new InvalidOperationException("Test serialization failure.");
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
