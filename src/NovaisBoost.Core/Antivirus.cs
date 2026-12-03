namespace NovaisBoost.Core;

/// <summary>Products registered in Windows Security Center (F29.4).</summary>
public static class Antivirus
{
    /// <summary>Security Center names without Microsoft Defender, blanks and duplicates, sorted.</summary>
    public static string[] ThirdParty(IEnumerable<string> names) => names.Select(name => name.Trim())
        .Where(name => name.Length > 0 && !name.Contains("Windows Defender", StringComparison.OrdinalIgnoreCase) &&
            !name.Contains("Microsoft Defender", StringComparison.OrdinalIgnoreCase))
        .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToArray();
}
