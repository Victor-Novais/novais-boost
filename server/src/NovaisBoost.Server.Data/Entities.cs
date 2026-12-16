namespace NovaisBoost.Server.Data;

public sealed class InstallationRecord
{
    public Guid Id { get; set; }
    public required string PcName { get; set; }
    public required string TokenHash { get; set; }
    public DateTimeOffset FirstSeen { get; set; }
    public DateTimeOffset LastSeen { get; set; }
    public required string AppVersion { get; set; }
    public required string HwClass { get; set; }
    public string? WindowsBuild { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public bool Suspect { get; set; }
    public int InvalidSchemaCount { get; set; }
    public DateTimeOffset? InvalidSchemaWindowStartedAt { get; set; }
    public DateTimeOffset? SuspectMarkedAt { get; set; }
}

public sealed class BetaCodeRecord
{
    public Guid Id { get; set; }
    public required string CodeHash { get; set; }
    public required string Label { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class RawReportRecord
{
    public Guid Id { get; set; }
    public Guid InstallationId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public required string Sha256 { get; set; }
    public int SchemaVersion { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset? ProjectedAt { get; set; }
    public string? ProjectionError { get; set; }
}

public sealed class RunRecord
{
    public Guid Id { get; set; }
    public Guid ReportId { get; set; }
    public Guid InstallationId { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public long DurationMs { get; set; }
    public required string Mode { get; set; }
    public string? Level { get; set; }
    public string? Game { get; set; }
    public string? Profile { get; set; }
    public required string AppVersion { get; set; }
    public string? WindowsVersion { get; set; }
    public string? WindowsBuild { get; set; }
    public string? WindowsEdition { get; set; }
    public string? Cpu { get; set; }
    public string? CpuVendor { get; set; }
    public string? Gpu { get; set; }
    public string? GpuVendor { get; set; }
    public double? RamGb { get; set; }
    public int? RamMts { get; set; }
    public bool? IsNotebook { get; set; }
    public bool? OnBattery { get; set; }
    public int? HealthBefore { get; set; }
    public int? HealthAfter { get; set; }
    public double? GainIndex { get; set; }
    public double? GainCiLow { get; set; }
    public double? GainCiHigh { get; set; }
    public double? GainCv { get; set; }
    public int? OpinionRating { get; set; }
    public string? OpinionComment { get; set; }
    public bool? RestorePointCreated { get; set; }
    public string? BackupId { get; set; }
    public bool Complete { get; set; }
}

public sealed class RunTweakRecord
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public required string TweakId { get; set; }
    public required string Name { get; set; }
    public bool Planned { get; set; }
    public required string Status { get; set; }
    public string? Reason { get; set; }
    public string? ReasonDetail { get; set; }
    public string? Error { get; set; }
    public bool RequiresReboot { get; set; }
    public string? Values { get; set; }
}

public sealed class RunProblemRecord
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public required string Phase { get; set; }
    public required string RuleId { get; set; }
    public required string Severity { get; set; }
    public required string Title { get; set; }
    public required string State { get; set; }
}

public sealed class RunRepairRecord
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public required string RepairId { get; set; }
    public required string Status { get; set; }
    public string? Error { get; set; }
}

public sealed class RunErrorRecord
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public required string Stage { get; set; }
    public string? Type { get; set; }
    public required string Message { get; set; }
    public required string Signature { get; set; }
}

public sealed class RunMetricRecord
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public required string Phase { get; set; }
    public required string Key { get; set; }
    public double? Value { get; set; }
    public string? Unit { get; set; }
}

public sealed class ErrorReportRecord
{
    public Guid Id { get; set; }
    public Guid InstallationId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public required string AppVersion { get; set; }
    public required string WindowsBuild { get; set; }
    public required string Type { get; set; }
    public required string Message { get; set; }
    public required string StackSignature { get; set; }
    public required string Body { get; set; }
}

public sealed class CommunityResultRecord
{
    public Guid Id { get; set; }
    public Guid InstallationId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public required string Cpu { get; set; }
    public required string Gpu { get; set; }
    public int RamGb { get; set; }
    public int RamMts { get; set; }
    public required string WindowsBuild { get; set; }
    public required string Month { get; set; }
    public required string Tweak { get; set; }
    public required string Group { get; set; }
    public required string Game { get; set; }
    public required string Verdict { get; set; }
    public double AverageFpsChange { get; set; }
    public double OnePercentLowChange { get; set; }
    public double CiLowPercent { get; set; }
    public double CiHighPercent { get; set; }
    public required string AppVersion { get; set; }
    public required string HwClass { get; set; }
}

public sealed class AlertRecord
{
    public Guid Id { get; set; }
    public required string Kind { get; set; }
    public required string Key { get; set; }
    public required string Severity { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public required string Details { get; set; }
}

public sealed class ServerSessionRecord
{
    public Guid Id { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? StoppedAt { get; set; }
    public required string Label { get; set; }
    public bool BackupOk { get; set; }
}

public sealed class AdminUserRecord
{
    public Guid Id { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public string? TotpSecretEnc { get; set; }
    public int FailedAttempts { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public long? LastTotpStep { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class AdminLoginChallengeRecord
{
    public Guid Id { get; set; }
    public Guid AdminId { get; set; }
    public required string TokenHash { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
}

public sealed class AdminAuthSessionRecord
{
    public Guid Id { get; set; }
    public Guid AdminId { get; set; }
    public required string TokenHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class AuditLogRecord
{
    public Guid Id { get; set; }
    public DateTimeOffset At { get; set; }
    public Guid? AdminId { get; set; }
    public required string Action { get; set; }
    public string? Target { get; set; }
    public required string Details { get; set; }
}

public sealed class SettingRecord
{
    public required string Key { get; set; }
    public required string Value { get; set; }
}
