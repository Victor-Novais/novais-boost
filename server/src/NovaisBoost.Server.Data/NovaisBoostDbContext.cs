using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace NovaisBoost.Server.Data;

public sealed class NovaisBoostDbContext(DbContextOptions<NovaisBoostDbContext> options) : DbContext(options)
{
    public DbSet<InstallationRecord> Installations => Set<InstallationRecord>();
    public DbSet<BetaCodeRecord> BetaCodes => Set<BetaCodeRecord>();
    public DbSet<RawReportRecord> ReportsRaw => Set<RawReportRecord>();
    public DbSet<RunRecord> Runs => Set<RunRecord>();
    public DbSet<RunTweakRecord> RunTweaks => Set<RunTweakRecord>();
    public DbSet<RunProblemRecord> RunProblems => Set<RunProblemRecord>();
    public DbSet<RunRepairRecord> RunRepairs => Set<RunRepairRecord>();
    public DbSet<RunErrorRecord> RunErrors => Set<RunErrorRecord>();
    public DbSet<RunMetricRecord> RunMetrics => Set<RunMetricRecord>();
    public DbSet<ErrorReportRecord> ErrorReports => Set<ErrorReportRecord>();
    public DbSet<CommunityResultRecord> CommunityResults => Set<CommunityResultRecord>();
    public DbSet<AlertRecord> Alerts => Set<AlertRecord>();
    public DbSet<ServerSessionRecord> ServerSessions => Set<ServerSessionRecord>();
    public DbSet<AdminUserRecord> AdminUsers => Set<AdminUserRecord>();
    public DbSet<AdminLoginChallengeRecord> AdminLoginChallenges => Set<AdminLoginChallengeRecord>();
    public DbSet<AdminAuthSessionRecord> AdminAuthSessions => Set<AdminAuthSessionRecord>();
    public DbSet<AuditLogRecord> AuditLog => Set<AuditLogRecord>();
    public DbSet<SettingRecord> Settings => Set<SettingRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InstallationRecord>().ToTable("installations").HasKey(row => row.Id);
        modelBuilder.Entity<InstallationRecord>().HasIndex(row => row.LastSeen);
        modelBuilder.Entity<InstallationRecord>().HasIndex(row => row.HwClass);
        modelBuilder.Entity<InstallationRecord>().HasIndex(row => row.TokenHash).IsUnique();

        modelBuilder.Entity<BetaCodeRecord>().ToTable("beta_codes").HasKey(row => row.Id);
        modelBuilder.Entity<BetaCodeRecord>().HasIndex(row => row.CodeHash).IsUnique();

        modelBuilder.Entity<RawReportRecord>().ToTable("reports_raw").HasKey(row => row.Id);
        modelBuilder.Entity<RawReportRecord>().HasIndex(row => row.Sha256).IsUnique();
        modelBuilder.Entity<RawReportRecord>().HasIndex(row => new { row.InstallationId, row.ReceivedAt });
        modelBuilder.Entity<RawReportRecord>().Property(row => row.Body).HasColumnType("jsonb");
        modelBuilder.Entity<RawReportRecord>().HasOne<InstallationRecord>().WithMany().HasForeignKey(row => row.InstallationId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RunRecord>().ToTable("runs").HasKey(row => row.Id);
        modelBuilder.Entity<RunRecord>().HasIndex(row => row.ReportId).IsUnique();
        modelBuilder.Entity<RunRecord>().HasIndex(row => row.StartedAt);
        modelBuilder.Entity<RunRecord>().HasIndex(row => row.AppVersion);
        modelBuilder.Entity<RunRecord>().HasIndex(row => new { row.CpuVendor, row.GpuVendor });
        modelBuilder.Entity<RunRecord>().HasIndex(row => row.InstallationId);
        modelBuilder.Entity<RunRecord>().HasOne<RawReportRecord>().WithMany().HasForeignKey(row => row.ReportId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<RunRecord>().HasOne<InstallationRecord>().WithMany().HasForeignKey(row => row.InstallationId).OnDelete(DeleteBehavior.Cascade);

        ConfigureRunChild<RunTweakRecord>(modelBuilder, "run_tweaks");
        modelBuilder.Entity<RunTweakRecord>().HasIndex(row => new { row.TweakId, row.Status });
        modelBuilder.Entity<RunTweakRecord>().Property(row => row.Values).HasColumnType("jsonb");
        modelBuilder.Entity<RunTweakRecord>().HasOne<RunRecord>().WithMany().HasForeignKey(row => row.RunId).OnDelete(DeleteBehavior.Cascade);

        ConfigureRunChild<RunProblemRecord>(modelBuilder, "run_problems");
        modelBuilder.Entity<RunProblemRecord>().HasIndex(row => new { row.RuleId, row.Phase });
        modelBuilder.Entity<RunProblemRecord>().HasOne<RunRecord>().WithMany().HasForeignKey(row => row.RunId).OnDelete(DeleteBehavior.Cascade);

        ConfigureRunChild<RunRepairRecord>(modelBuilder, "run_repairs");
        modelBuilder.Entity<RunRepairRecord>().HasIndex(row => row.RepairId);
        modelBuilder.Entity<RunRepairRecord>().HasOne<RunRecord>().WithMany().HasForeignKey(row => row.RunId).OnDelete(DeleteBehavior.Cascade);

        ConfigureRunChild<RunErrorRecord>(modelBuilder, "run_errors");
        modelBuilder.Entity<RunErrorRecord>().HasIndex(row => row.Signature);
        modelBuilder.Entity<RunErrorRecord>().HasOne<RunRecord>().WithMany().HasForeignKey(row => row.RunId).OnDelete(DeleteBehavior.Cascade);

        ConfigureRunChild<RunMetricRecord>(modelBuilder, "run_metrics");
        modelBuilder.Entity<RunMetricRecord>().HasIndex(row => new { row.Key, row.Phase });
        modelBuilder.Entity<RunMetricRecord>().HasOne<RunRecord>().WithMany().HasForeignKey(row => row.RunId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ErrorReportRecord>().ToTable("error_reports").HasKey(row => row.Id);
        modelBuilder.Entity<ErrorReportRecord>().HasIndex(row => row.StackSignature);
        modelBuilder.Entity<ErrorReportRecord>().HasIndex(row => row.ReceivedAt);
        modelBuilder.Entity<ErrorReportRecord>().Property(row => row.Body).HasColumnType("jsonb");
        modelBuilder.Entity<ErrorReportRecord>().HasOne<InstallationRecord>().WithMany().HasForeignKey(row => row.InstallationId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CommunityResultRecord>().ToTable("community_results").HasKey(row => row.Id);
        modelBuilder.Entity<CommunityResultRecord>().HasIndex(row => new { row.Tweak, row.HwClass });
        modelBuilder.Entity<CommunityResultRecord>().HasOne<InstallationRecord>().WithMany().HasForeignKey(row => row.InstallationId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AlertRecord>().ToTable("alerts").HasKey(row => row.Id);
        modelBuilder.Entity<AlertRecord>().HasIndex(row => new { row.Kind, row.Key }).IsUnique().HasFilter("resolved_at IS NULL");
        modelBuilder.Entity<AlertRecord>().Property(row => row.Details).HasColumnType("jsonb");

        modelBuilder.Entity<ServerSessionRecord>().ToTable("server_sessions").HasKey(row => row.Id);
        modelBuilder.Entity<ServerSessionRecord>().HasIndex(row => row.StartedAt);
        modelBuilder.Entity<ServerSessionRecord>().HasIndex(row => row.StoppedAt).IsUnique().HasFilter("stopped_at IS NULL");

        modelBuilder.Entity<AdminUserRecord>().ToTable("admin_users").HasKey(row => row.Id);
        modelBuilder.Entity<AdminUserRecord>().HasIndex(row => row.Email).IsUnique();

        modelBuilder.Entity<AdminLoginChallengeRecord>().ToTable("admin_login_challenges").HasKey(row => row.Id);
        modelBuilder.Entity<AdminLoginChallengeRecord>().HasIndex(row => row.TokenHash).IsUnique();
        modelBuilder.Entity<AdminLoginChallengeRecord>().HasIndex(row => row.ExpiresAt);
        modelBuilder.Entity<AdminLoginChallengeRecord>().HasOne<AdminUserRecord>().WithMany().HasForeignKey(row => row.AdminId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AdminAuthSessionRecord>().ToTable("admin_auth_sessions").HasKey(row => row.Id);
        modelBuilder.Entity<AdminAuthSessionRecord>().HasIndex(row => row.TokenHash).IsUnique();
        modelBuilder.Entity<AdminAuthSessionRecord>().HasIndex(row => row.ExpiresAt);
        modelBuilder.Entity<AdminAuthSessionRecord>().HasOne<AdminUserRecord>().WithMany().HasForeignKey(row => row.AdminId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AuditLogRecord>().ToTable("audit_log").HasKey(row => row.Id);
        modelBuilder.Entity<AuditLogRecord>().HasIndex(row => row.At);
        modelBuilder.Entity<AuditLogRecord>().Property(row => row.Details).HasColumnType("jsonb");
        modelBuilder.Entity<AuditLogRecord>().HasOne<AdminUserRecord>().WithMany().HasForeignKey(row => row.AdminId).OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<SettingRecord>().ToTable("settings").HasKey(row => row.Key);
        modelBuilder.Entity<SettingRecord>().Property(row => row.Value).HasColumnType("jsonb");

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(ToSnakeCase(property.Name));
                if (property.ClrType == typeof(Guid))
                {
                    property.ValueGenerated = ValueGenerated.Never;
                }

                if (Nullable.GetUnderlyingType(property.ClrType) == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset))
                {
                    property.SetColumnType("timestamp with time zone");
                }
            }
        }
    }

    private static void ConfigureRunChild<TEntity>(ModelBuilder modelBuilder, string tableName)
        where TEntity : class
    {
        modelBuilder.Entity<TEntity>().ToTable(tableName).HasKey("Id");
        modelBuilder.Entity<TEntity>().HasIndex("RunId");
    }

    private static string ToSnakeCase(string value)
    {
        var result = new System.Text.StringBuilder(value.Length + 8);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsUpper(character) && index > 0 &&
                (char.IsLower(value[index - 1]) || (index + 1 < value.Length && char.IsLower(value[index + 1]))))
            {
                result.Append('_');
            }

            result.Append(char.ToLowerInvariant(character));
        }

        return result.ToString();
    }
}
