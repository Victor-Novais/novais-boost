using System.Text.RegularExpressions;

namespace NovaisBoost.Core;

public enum OptimizerTraceKind { InstalledProgram, RunningProcess, PowerPlan, InterruptAffinity, Repair }

public sealed record OptimizerTrace(OptimizerTraceKind Kind, string Detail, string Source, string? Optimizer = null);

public static class OptimizerTraces
{
    public static IReadOnlyList<OptimizerTrace> Collect(IEnumerable<OptimizerDefinition> definitions,
        IEnumerable<string> installedPrograms, IEnumerable<string> processNames, IEnumerable<PowerPlanInfo> plans,
        IEnumerable<InterruptAffinity> affinity, IEnumerable<TweakDefinition> repairs)
    {
        var traces = new List<OptimizerTrace>();
        var programs = installedPrograms.ToArray();
        var processes = processNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var customPlans = plans.Where(plan => !plan.IsWindowsDefault).ToArray();
        foreach (var definition in definitions)
        {
            traces.AddRange(programs.Where(program => Matches(program, definition.DisplayNames))
                .Select(program => new OptimizerTrace(OptimizerTraceKind.InstalledProgram, program, "Uninstall + data/optimizers.json", definition.Name)));
            traces.AddRange(definition.Processes.Where(processes.Contains)
                .Select(process => new OptimizerTrace(OptimizerTraceKind.RunningProcess, process, "Process.GetProcesses + data/optimizers.json", definition.Name)));
            traces.AddRange(customPlans.Where(plan => Matches(plan.Name, definition.PowerPlanNames ?? []))
                .Select(plan => new OptimizerTrace(OptimizerTraceKind.PowerPlan, plan.Name, "powercfg /list + data/optimizers.json", definition.Name)));
        }
        traces.AddRange(affinity.Where(device => device.Policy != 0 || device.Mask is not null)
            .Select(device => new OptimizerTrace(OptimizerTraceKind.InterruptAffinity, device.Device, "Interrupt Management/Affinity Policy")));
        traces.AddRange(repairs.Select(repair => new OptimizerTrace(OptimizerTraceKind.Repair, repair.Name, repair.Id)));
        return traces.Distinct().ToArray();
    }

    public static string Describe(IReadOnlyList<OptimizerTrace> traces) => string.Join(", ",
        traces.Select(trace => trace.Optimizer ?? trace.Detail).Distinct(StringComparer.OrdinalIgnoreCase));

    private static bool Matches(string value, string[] patterns) => patterns.Any(pattern => Regex.IsMatch(value, pattern, RegexOptions.IgnoreCase));
}
