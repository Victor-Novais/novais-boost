namespace NovaisBoost.Core;

/// <summary>Core convenience methods that use the localized replacement configured by Strings.</summary>
public static class RunReportPrivacy
{
    public static RunReport Redact(RunReport report, IEnumerable<string>? privateValues = null, string? language = null)
    {
        var actualLanguage = language ?? Strings.Language;
        return RunReportPrivacyRedactor.Redact(report, Strings.In(actualLanguage, "runReport.value.redacted"), privateValues);
    }

    public static string RedactText(string value, IEnumerable<string>? privateValues = null, string? language = null)
    {
        var actualLanguage = language ?? Strings.Language;
        return RunReportPrivacyRedactor.RedactText(value, Strings.In(actualLanguage, "runReport.value.redacted"), privateValues);
    }
}
