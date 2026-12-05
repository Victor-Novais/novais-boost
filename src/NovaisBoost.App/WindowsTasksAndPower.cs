using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed class WindowsScheduledTasks(IActionLog log, Func<string, string[], string>? run = null) : IScheduledTasks
{
    private static readonly XNamespace Task = "http://schemas.microsoft.com/windows/2004/02/mit/task";
    private readonly Func<string, string[], string> _run = run ?? WindowsCommand.Run;

    public TaskState Get(string path)
    {
        string xml;
        try
        {
            xml = _run("schtasks.exe", ["/query", "/tn", path, "/xml"]);
        }
        catch (Win32Exception error)
        {
            // schtasks reports a missing task with a nonzero exit code; such tasks are skipped.
            log.Info($"Tarefa {path} não encontrada ({error.Message}).");
            return new TaskState(false, false);
        }

        var start = xml.IndexOf('<');
        var document = XDocument.Parse(start > 0 ? xml[start..] : xml);
        var enabled = document.Root?.Element(Task + "Settings")?.Element(Task + "Enabled")?.Value;
        return new TaskState(true, enabled is null || bool.Parse(enabled));
    }

    public void SetEnabled(string path, bool enabled) =>
        _run("schtasks.exe", ["/change", "/tn", path, enabled ? "/enable" : "/disable"]);
}

internal interface IWindowsPowerSystem
{
    uint Probe(Guid scheme);
    (uint Error, uint Value) Read(Guid scheme, Guid subgroup, Guid setting, bool pluggedIn);
    Guid Active();
    void Run(params string[] args);
}

internal sealed class WindowsPowerPlans(IWindowsPowerSystem system) : IPowerPlans
{
    private const uint NotFound = 2;
    private static readonly Guid HighPerformance = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");

    public WindowsPowerPlans() : this(new WindowsPowerSystem()) { }

    public PowerPlanState Read(PowerPlanAction plan)
    {
        if (!Exists(plan.Id))
            return new PowerPlanState(false, null);

        var settings = plan.Settings.Select(setting =>
        {
            var ac = system.Read(plan.Id, setting.Subgroup, setting.Setting, pluggedIn: true);
            Check(ac.Error, "ler (AC)");
            var dc = system.Read(plan.Id, setting.Subgroup, setting.Setting, pluggedIn: false);
            Check(dc.Error, "ler (DC)");
            return setting with { Ac = ac.Value, Dc = dc.Value };
        }).ToArray();
        return new PowerPlanState(true, settings);
    }

    public void Write(PowerPlanAction plan, PowerPlanState state)
    {
        var id = plan.Id.ToString("D");
        if (!state.Exists)
        {
            if (!Exists(plan.Id))
                return;
            if (system.Active() == plan.Id)
                throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.93601de69f0bfac7", ((object?)(plan.Name) ?? string.Empty)));
            system.Run("/delete", id);
            return;
        }

        if (!Exists(plan.Id))
        {
            try
            {
                system.Run("/duplicatescheme", plan.Template.ToString("D"), id);
            }
            catch (Win32Exception)
            {
                // Some editions hide the Ultimate Performance template; High Performance is always present.
                system.Run("/duplicatescheme", HighPerformance.ToString("D"), id);
            }
            system.Run("/changename", id, plan.Name, global::NovaisBoost.Core.Strings.T("legacy.11ea44b7ef2952ef"));
        }

        foreach (var setting in state.Settings ?? [])
        {
            string[] target = [id, setting.Subgroup.ToString("D"), setting.Setting.ToString("D")];
            system.Run(["/setacvalueindex", .. target, setting.Ac.ToString(CultureInfo.InvariantCulture)]);
            system.Run(["/setdcvalueindex", .. target, setting.Dc.ToString(CultureInfo.InvariantCulture)]);
        }

        // Values written to the active plan only take effect when it is re-applied.
        if (system.Active() == plan.Id)
            system.Run("/setactive", id);
    }

    private bool Exists(Guid scheme)
    {
        var result = system.Probe(scheme);
        if (result == NotFound)
            return false;
        Check(result, "localizar");
        return true;
    }

    private static void Check(uint result, string operation)
    {
        if (result != 0)
            throw new Win32Exception((int)result, global::NovaisBoost.Core.Strings.T("legacy.84b54101f2b014ab", ((object?)(operation) ?? string.Empty), ((object?)(result) ?? string.Empty)));
    }
}

internal sealed class WindowsPowerSystem : IWindowsPowerSystem
{
    public uint Probe(Guid scheme)
    {
        uint size = 0;
        return PowerReadFriendlyName(IntPtr.Zero, ref scheme, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, ref size);
    }

    public (uint Error, uint Value) Read(Guid scheme, Guid subgroup, Guid setting, bool pluggedIn)
    {
        var error = pluggedIn
            ? PowerReadACValueIndex(IntPtr.Zero, ref scheme, ref subgroup, ref setting, out var value)
            : PowerReadDCValueIndex(IntPtr.Zero, ref scheme, ref subgroup, ref setting, out value);
        return (error, value);
    }

    public Guid Active() => new WindowsPowerConfig().GetActiveScheme();
    public void Run(params string[] args) => WindowsCommand.Run("powercfg.exe", args);

    [DllImport("powrprof.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PowerReadFriendlyName(IntPtr root, ref Guid scheme, IntPtr subgroup, IntPtr setting, IntPtr buffer, ref uint size);

    [DllImport("powrprof.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PowerReadACValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, out uint value);

    [DllImport("powrprof.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint PowerReadDCValueIndex(IntPtr root, ref Guid scheme, ref Guid subgroup, ref Guid setting, out uint value);
}
