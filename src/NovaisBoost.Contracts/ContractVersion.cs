namespace NovaisBoost.Core;

/// <summary>Version of the shared client/server contract.</summary>
public static class ContractVersion
{
    public const int Current = RunReport.CurrentSchemaVersion;
}

/// <summary>A stable validation error that does not include report values.</summary>
public sealed record ContractError(string Code, string Path, string Message);
