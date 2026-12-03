using System.Globalization;
using System.Text.RegularExpressions;

namespace NovaisBoost.Core;

/// <summary>
/// F36.12 (RM-08): the CAS latency a kit is sold with, read from its part number. It is the nominal value of the XMP/EXPO
/// profile, not a reading of the memory controller (that needs a driver and stays a bridge).
/// </summary>
public static partial class MemoryPartNumbers
{
    public static int? NominalCasLatency(string? manufacturer, string? partNumber)
    {
        if (string.IsNullOrWhiteSpace(partNumber))
            return null;
        var part = partNumber.Trim().ToUpperInvariant();
        var maker = manufacturer?.Trim().ToUpperInvariant() ?? "";
        Match? match = maker switch
        {
            _ when maker.Contains("G.SKILL", StringComparison.Ordinal) || part.StartsWith("F4-", StringComparison.Ordinal) ||
                   part.StartsWith("F5-", StringComparison.Ordinal) => GSkill().Match(part),
            _ when part.StartsWith("KVR", StringComparison.Ordinal) => KingstonValue().Match(part),
            _ when part.StartsWith("CT", StringComparison.Ordinal) => Crucial().Match(part),
            _ => null
        };
        if (match is not null)
            return Latency(match);
        // Generic: the last "C" + two digits that is a plausible latency (TeamGroup ...HC38ADC01 ends in a revision "C01").
        return Generic().Matches(part).Reverse().Select(Latency).FirstOrDefault(cl => cl is not null);
    }

    private static int? Latency(Match match) =>
        match.Success && int.TryParse(match.Groups["cl"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var cl) &&
            cl is >= 10 and <= 60 ? cl : null;

    /// <summary>F5-6000J3038F16G: the letter after the speed is followed by CL (30); F4-3600C16D-16GTZ: C16.</summary>
    [GeneratedRegex(@"^F[3-5]-\d{4}[A-Z](?<cl>\d{2})")]
    private static partial Regex GSkill();

    /// <summary>KVR48U40BS8-16: speed 48, U(nbuffered), CL 40.</summary>
    [GeneratedRegex(@"^KVR\d{2}[A-Z](?<cl>\d{2})")]
    private static partial Regex KingstonValue();

    /// <summary>CT16G56C46U5: 16 GB, 5600, CL 46.</summary>
    [GeneratedRegex(@"G\d{2}C(?<cl>\d{2})")]
    private static partial Regex Crucial();

    /// <summary>Corsair CMK32GX5M2B5200C40, Kingston FURY KF560C30BB-16, TeamGroup ...HC38...: "C" + two digits.</summary>
    [GeneratedRegex(@"C(?<cl>\d{2})")]
    private static partial Regex Generic();
}
