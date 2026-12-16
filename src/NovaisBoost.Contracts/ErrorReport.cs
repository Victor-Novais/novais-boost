namespace NovaisBoost.Core;

/// <summary>What an error report contains: never paths, user names, the PC name or the list of programs.</summary>
public sealed record ErrorReport(string Version, string WindowsBuild, string Type, string Message, string[] Stack,
    DateTimeOffset When);
