using System.Text.Json.Serialization;

namespace NovaisBoost.Core;

/// <summary>
/// What one A/B test sends. Hardware models, the Windows build, tested tweaks and the relative result only:
/// never a name, e-mail, serial number, IP, machine name or list of programs. The date is the month only.
/// </summary>
public sealed record CommunityResult(string Cpu, string Gpu, int RamGb, int RamMts, string WindowsBuild, string Month,
    string[] Tweaks, string Group, string Game, string Verdict, double AverageFpsChange, double OnePercentLowChange,
    double CiLowPercent, double CiHighPercent, string AppVersion);

/// <summary>Aggregate for one tweak on one hardware class, as returned by GET /v1/evidence.</summary>
/// <param name="Worse">How many results came out worse. Absent in older answers, which count as zero.</param>
public sealed record CommunityEvidence(string Tweak, int Samples, double OnePercentLowChange, double CiLowPercent,
    double CiHighPercent, int Worse = 0);

public sealed record CommunityClassSummary(
    [property: JsonPropertyName("class")] string HardwareClass,
    int Results,
    IReadOnlyList<CommunityEvidence> Tweaks);
