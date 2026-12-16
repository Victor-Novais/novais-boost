using System.Text;
using System.Text.Json;

namespace NovaisBoost.Core;

/// <summary>Validates a report before it is queued or accepted by the server.</summary>
public static class RunReportValidator
{
    public const int MaximumPayloadBytes = 1_048_576;
    public const int MaximumTextLength = 4_096;
    public static readonly TimeSpan MaximumRunDuration = TimeSpan.FromHours(24);
    public static readonly TimeSpan MaximumReportAge = TimeSpan.FromDays(365);
    public static readonly TimeSpan AllowedFutureClockSkew = TimeSpan.FromMinutes(5);

    private static readonly Dictionary<string, int> FieldLimits = new(StringComparer.Ordinal)
    {
        ["pcName"] = 40,
        ["installationId"] = 36,
        ["appVersion"] = 64,
        ["game"] = 128,
        ["profile"] = 128,
        ["cpu"] = 256,
        ["model"] = 256,
        ["driverVersion"] = 128,
        ["storageDevices"] = 256,
        ["name"] = 256,
        ["memoryProfile"] = 128,
        ["windowsVersion"] = 128,
        ["windowsBuild"] = 64,
        ["windowsEdition"] = 128,
        ["architecture"] = 64,
        ["antiCheatsDetected"] = 128,
        ["id"] = 128,
        ["tweakId"] = 128,
        ["target"] = 256,
        ["valueBefore"] = 1_024,
        ["valueExpected"] = 1_024,
        ["valueAfter"] = 1_024,
        ["title"] = 512,
        ["detail"] = MaximumTextLength,
        ["action"] = MaximumTextLength,
        ["reasonDetail"] = MaximumTextLength,
        ["error"] = MaximumTextLength,
        ["message"] = MaximumTextLength,
        ["comment"] = 2_000,
        ["stage"] = 128,
        ["unit"] = 64,
        ["status"] = 128,
        ["payloadSha256"] = 64,
        ["dataSent"] = 128,
        ["warnings"] = MaximumTextLength
    };

    /// <summary>Returns stable errors only; values from the report are never copied into an error.</summary>
    public static IReadOnlyList<ContractError> Validate(RunReport? report)
    {
        var errors = new List<ContractError>();
        if (report is null)
        {
            errors.Add(Error("invalid_report", "$", "A report is required."));
            return errors;
        }

        if (report.SchemaVersion != RunReport.CurrentSchemaVersion)
            errors.Add(Error("invalid_schema", "schemaVersion", "The report schema version is not supported."));

        ValidateRequiredSections(report, errors);
        if (errors.Count > 0)
            return errors;

        var identification = report.Identification;
        if (identification.InstallationId is null || identification.InstallationId == Guid.Empty)
            errors.Add(Error("invalid_installation_id", "identification.installationId", "A non-empty installation ID is required."));
        if (!IsPcNameValid(identification.PcName))
            errors.Add(Error("invalid_pc_name", "identification.pcName", "The PC name must contain 3 to 40 letters, numbers, spaces, or hyphens."));
        if (!Enum.IsDefined(identification.Mode))
            errors.Add(Error("invalid_value", "identification.mode", "The report mode is not supported."));
        if (identification.SelectedLevel is { } level && !Enum.IsDefined(level))
            errors.Add(Error("invalid_value", "identification.selectedLevel", "The selected level is not supported."));

        if (!report.Consent.UserConsentGiven.GetValueOrDefault())
            errors.Add(Error("consent_missing", "consent.userConsentGiven", "Explicit consent is required."));

        var now = DateTimeOffset.UtcNow;
        if (identification.StartedAt == default || identification.StartedAt > now + AllowedFutureClockSkew ||
            identification.StartedAt < now - MaximumReportAge)
            errors.Add(Error("invalid_date", "identification.startedAt", "The report date is outside the accepted range."));
        if (identification.Duration < TimeSpan.Zero || identification.Duration > MaximumRunDuration)
            errors.Add(Error("invalid_duration", "identification.duration", "The run duration is outside the accepted range."));
        if (report.Consent.SentAt is { } sentAt && (sentAt == default || sentAt > now + AllowedFutureClockSkew))
            errors.Add(Error("invalid_date", "consent.sentAt", "The consent date is outside the accepted range."));

        ValidateEnumValues(report, errors);
        ValidateSerializedLimits(report, errors);
        return errors;
    }

    private static void ValidateRequiredSections(RunReport report, List<ContractError> errors)
    {
        Required(report.Identification, "identification", errors);
        Required(report.HardwareAndSystem, "hardwareAndSystem", errors);
        Required(report.DiagnosisBefore, "diagnosisBefore", errors);
        Required(report.Plan, "plan", errors);
        Required(report.Protection, "protection", errors);
        Required(report.TweakResults, "tweakResults", errors);
        Required(report.Repairs, "repairs", errors);
        Required(report.DiagnosisAfter, "diagnosisAfter", errors);
        Required(report.Measurement, "measurement", errors);
        Required(report.ErrorsAndWarnings, "errorsAndWarnings", errors);
        Required(report.TesterOpinion, "testerOpinion", errors);
        Required(report.Consent, "consent", errors);

        if (report.HardwareAndSystem is { } hardware)
        {
            Required(hardware.Gpus, "hardwareAndSystem.gpus", errors);
            Required(hardware.StorageDevices, "hardwareAndSystem.storageDevices", errors);
            Required(hardware.Displays, "hardwareAndSystem.displays", errors);
            Required(hardware.AntiCheatsDetected, "hardwareAndSystem.antiCheatsDetected", errors);
        }
        ValidateDiagnosis(report.DiagnosisBefore, "diagnosisBefore", errors);
        ValidateDiagnosis(report.DiagnosisAfter, "diagnosisAfter", errors);
        if (report.Plan is { } plan)
        {
            Required(plan.Included, "plan.included", errors);
            Required(plan.Excluded, "plan.excluded", errors);
        }
        if (report.Repairs is { } repairs)
            Required(repairs.Results, "repairs.results", errors);
        if (report.ErrorsAndWarnings is { } messages)
        {
            Required(messages.Errors, "errorsAndWarnings.errors", errors);
            Required(messages.Warnings, "errorsAndWarnings.warnings", errors);
            Required(messages.StageDurations, "errorsAndWarnings.stageDurations", errors);
        }
        if (report.Consent is { } consent)
            Required(consent.DataSent, "consent.dataSent", errors);
    }

    private static void ValidateDiagnosis(RunReportDiagnosis? diagnosis, string path, List<ContractError> errors)
    {
        if (diagnosis is null)
            return;
        Required(diagnosis.Problems, $"{path}.problems", errors);
        Required(diagnosis.KeyMetrics, $"{path}.keyMetrics", errors);
        Required(diagnosis.ResolvedProblems, $"{path}.resolvedProblems", errors);
        Required(diagnosis.ContinuingProblems, $"{path}.continuingProblems", errors);
        Required(diagnosis.NewProblems, $"{path}.newProblems", errors);
    }

    private static void ValidateEnumValues(RunReport report, List<ContractError> errors)
    {
        ValidateProblems(report.DiagnosisBefore, "diagnosisBefore", errors);
        ValidateProblems(report.DiagnosisAfter, "diagnosisAfter", errors);
        foreach (var tweak in report.TweakResults)
        {
            if (tweak is null || tweak.Outcome is null)
            {
                errors.Add(Error("invalid_report", "tweakResults", "A tweak outcome is missing."));
                continue;
            }
            if (!Enum.IsDefined(tweak.Outcome.Status) ||
                tweak.Outcome.Reason is { } reason && !Enum.IsDefined(reason))
                errors.Add(Error("invalid_value", "tweakResults", "A tweak outcome contains an unsupported value."));
        }
    }

    private static void ValidateProblems(RunReportDiagnosis diagnosis, string path, List<ContractError> errors)
    {
        foreach (var (items, name) in new[]
        {
            (diagnosis.Problems, "problems"), (diagnosis.ResolvedProblems, "resolvedProblems"),
            (diagnosis.ContinuingProblems, "continuingProblems"), (diagnosis.NewProblems, "newProblems")
        })
        {
            foreach (var problem in items)
            {
                if (problem is null)
                {
                    errors.Add(Error("invalid_report", $"{path}.{name}", "A problem entry is missing."));
                    continue;
                }
                if (!Enum.IsDefined(problem.Severity))
                    errors.Add(Error("invalid_value", $"{path}.{name}", "A problem contains an unsupported severity."));
            }
        }
    }

    private static void ValidateSerializedLimits(RunReport report, List<ContractError> errors)
    {
        string json;
        try
        {
            json = RunReportJson.Serialize(report);
        }
        catch (Exception error) when (error is JsonException or NotSupportedException or InvalidOperationException)
        {
            errors.Add(Error("invalid_report", "$", "The report could not be serialized."));
            return;
        }

        if (Encoding.UTF8.GetByteCount(json) > MaximumPayloadBytes)
        {
            errors.Add(Error("payload_too_large", "$", "The report exceeds the maximum payload size."));
            return;
        }

        using var document = JsonDocument.Parse(json);
        InspectStrings(document.RootElement, "$", errors);
    }

    private static void InspectStrings(JsonElement element, string path, List<ContractError> errors)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
                InspectStrings(property.Value, $"{path}.{property.Name}", errors);
            return;
        }
        if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var child in element.EnumerateArray())
                InspectStrings(child, $"{path}[{index++}]", errors);
            return;
        }
        if (element.ValueKind != JsonValueKind.String)
            return;

        var fieldName = path[(path.LastIndexOf('.') + 1)..];
        if (fieldName.Length > 0 && fieldName[^1] == ']')
            fieldName = fieldName[..fieldName.LastIndexOf('[')];
        var maxLength = FieldLimits.TryGetValue(fieldName, out var limit) ? limit : MaximumTextLength;
        if (element.GetString() is { } text && UnicodeLength(text) > maxLength)
            errors.Add(Error("field_too_large", path, "A text field exceeds its maximum length."));
    }

    private static bool IsPcNameValid(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return false;
        var length = 0;
        foreach (var rune in name.EnumerateRunes())
        {
            length++;
            if (!Rune.IsLetterOrDigit(rune) && rune.Value is not (' ' or '-'))
                return false;
        }
        return length is >= 3 and <= 40;
    }

    private static int UnicodeLength(string value)
    {
        var length = 0;
        foreach (var _ in value.EnumerateRunes())
            length++;
        return length;
    }

    private static void Required<T>(T? value, string path, List<ContractError> errors) where T : class
    {
        if (value is null)
            errors.Add(Error("required_section_missing", path, "A required report section is missing."));
    }

    private static ContractError Error(string code, string path, string message) => new(code, path, message);
}
