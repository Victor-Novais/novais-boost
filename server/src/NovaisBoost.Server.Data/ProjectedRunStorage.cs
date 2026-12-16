using Microsoft.EntityFrameworkCore;

namespace NovaisBoost.Server.Data;

public static class ProjectedRunStorage
{
    public static void Add(NovaisBoostDbContext database, ProjectedRun projection)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(projection);
        foreach (var row in projection.Tweaks) row.Id = Guid.NewGuid();
        foreach (var row in projection.Problems) row.Id = Guid.NewGuid();
        foreach (var row in projection.Repairs) row.Id = Guid.NewGuid();
        foreach (var row in projection.Errors) row.Id = Guid.NewGuid();
        foreach (var row in projection.Metrics) row.Id = Guid.NewGuid();

        database.Runs.Add(projection.Run);
        database.RunTweaks.AddRange(projection.Tweaks);
        database.RunProblems.AddRange(projection.Problems);
        database.RunRepairs.AddRange(projection.Repairs);
        database.RunErrors.AddRange(projection.Errors);
        database.RunMetrics.AddRange(projection.Metrics);
    }
}
