using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NovaisBoost.Server.Data;

public sealed class NovaisBoostDbContextFactory : IDesignTimeDbContextFactory<NovaisBoostDbContext>
{
    public NovaisBoostDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("NOVAI_SERVER_DATABASE") ??
            "Host=localhost;Port=5432;Database=novais_design;Username=novais;Password=design-time-only";
        var options = new DbContextOptionsBuilder<NovaisBoostDbContext>()
            .UseNpgsql(connectionString, postgres => postgres.MigrationsAssembly(typeof(NovaisBoostDbContext).Assembly.FullName))
            .Options;
        return new NovaisBoostDbContext(options);
    }
}
