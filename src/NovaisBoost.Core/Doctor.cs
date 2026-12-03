namespace NovaisBoost.Core;

public enum DoctorStatus { Green, Yellow, Red }

public sealed record DoctorWindows(string Version, string? Release, string? Edition, int Build, int? Revision);
public sealed record DoctorWmi(string Name, long ElapsedMilliseconds, bool Responded, string? Error = null);
public sealed record DoctorDisk(string Drive, long? FreeBytes);
public sealed record DoctorGpu(string Name, GpuPciId? PciId);
public sealed record DoctorInput(DoctorWindows Windows, string Architecture, bool IsAdmin, IReadOnlyList<DoctorWmi> Wmi,
    bool? HasNvidia, bool? HasAmd, bool? Nvapi, bool? Nvml, bool? Adlx, string? PresentMonSha256, bool PresentMonExists,
    IReadOnlyList<DoctorDisk> Disks, IReadOnlyList<string>? Antivirus, bool? Domain, bool? Mdm, IReadOnlyList<string>? Optimizers,
    MemoryStats? MemoryLists = null, long? MemoryListsElapsedMilliseconds = null, IReadOnlyList<OptimizerTrace>? OptimizerTraces = null,
    IReadOnlyList<string>? CpuModels = null, IReadOnlyList<DoctorGpu>? GpuModels = null);
public sealed record DoctorCheck(string Id, DoctorStatus Status, string Detail);
public sealed record DoctorReport(string AppVersion, DoctorInput System, IReadOnlyList<DoctorCheck> Checks);

public static class Doctor
{
    public const long MinimumFreeBytes = 3L << 30;
    public const string PerfMemoryClass = "Win32_PerfFormattedData_PerfOS_Memory";

    public static DoctorReport Evaluate(DoctorInput input, string version)
    {
        var checks = new List<DoctorCheck>();
        void Add(string id, DoctorStatus status, string detail) => checks.Add(new(id, status, detail));
        var windows = input.Windows;
        var fullBuild = windows.Revision is { } revision ? $"{windows.Build}.{revision}" : $"{windows.Build}";
        Add("windows", WindowsSupport.Level(windows.Build) switch
            {
                WindowsSupportLevel.Full => DoctorStatus.Green,
                WindowsSupportLevel.ReadOnly => DoctorStatus.Yellow,
                _ => DoctorStatus.Red
            },
            Strings.T("doctor.windowsDetail", windows.Version, windows.Release ?? "—", windows.Edition ?? "—", fullBuild));
        var arm64 = input.Architecture.Equals("Arm64", StringComparison.OrdinalIgnoreCase);
        Add("architecture", input.Architecture.Equals("X64", StringComparison.OrdinalIgnoreCase) ? DoctorStatus.Green
                : arm64 ? DoctorStatus.Yellow : DoctorStatus.Red,
            arm64 ? Strings.T("doctor.arm64", input.Architecture) : input.Architecture);
        Add("admin", input.IsAdmin ? DoctorStatus.Green : DoctorStatus.Yellow, Strings.T(input.IsAdmin ? "doctor.adminYes" : "doctor.adminNo"));
        foreach (var wmi in input.Wmi)
        {
            var optionalFailure = !wmi.Responded && wmi.Name == PerfMemoryClass;
            var detail = wmi.Responded ? Strings.T("doctor.responded") : wmi.Error ?? Strings.T("doctor.unavailable");
            Add("wmi." + wmi.Name, !wmi.Responded && !optionalFailure ? DoctorStatus.Red :
                optionalFailure || wmi.ElapsedMilliseconds >= 2000 ? DoctorStatus.Yellow : DoctorStatus.Green,
                Strings.T("doctor.wmiDetail", wmi.ElapsedMilliseconds, optionalFailure ? $"{detail} · {Strings.T("doctor.perfMemoryUnused")}" : detail));
        }
        Add("memoryLists", input.MemoryLists is null ? DoctorStatus.Yellow : DoctorStatus.Green,
            input.MemoryLists is { } lists ? Strings.T("doctor.memoryListsDetail", lists.FreeBytes / 1_048_576d, lists.StandbyBytes / 1_048_576d)
                : Strings.T("doctor.unavailable"));
        AddLibrary("nvapi", input.Nvapi, input.HasNvidia);
        AddLibrary("nvml", input.Nvml, input.HasNvidia);
        AddLibrary("adlx", input.Adlx, input.HasAmd);

        var verified = input.PresentMonExists && string.Equals(input.PresentMonSha256, PresentMonTool.Sha256, StringComparison.OrdinalIgnoreCase);
        Add("presentmon", verified ? DoctorStatus.Green : input.PresentMonExists ? DoctorStatus.Red : DoctorStatus.Yellow,
            Strings.T(verified ? "doctor.presentmonValid" : !input.PresentMonExists ? "doctor.presentmonMissing" :
                input.PresentMonSha256 is null ? "doctor.unavailable" : "doctor.presentmonInvalid"));
        foreach (var disk in input.Disks)
            Add("disk." + disk.Drive, disk.FreeBytes switch { null => DoctorStatus.Yellow, < MinimumFreeBytes => DoctorStatus.Red, _ => DoctorStatus.Green },
                disk.FreeBytes is { } bytes ? Strings.T("doctor.diskDetail", bytes / (double)(1L << 30)) : Strings.T("doctor.unavailable"));
        AddList("antivirus", input.Antivirus, "doctor.noThirdPartyAntivirus");
        AddFlag("domain", input.Domain);
        AddFlag("mdm", input.Mdm);
        if (input.OptimizerTraces is { Count: > 0 } traces)
            Add("optimizers", DoctorStatus.Yellow, OptimizerTraces.Describe(traces));
        else
            AddList("optimizers", input.Optimizers);
        return new DoctorReport(version, input, checks);

        void AddLibrary(string id, bool? ready, bool? expected)
        {
            var unnecessary = ready == false && expected == false;
            Add(id, ready == true || unnecessary ? DoctorStatus.Green : DoctorStatus.Yellow,
                Strings.T(ready == true ? "doctor.loaded" : unnecessary ? "doctor.notApplicable" : "doctor.unavailable"));
        }

        void AddFlag(string id, bool? value) => Add(id, value == false ? DoctorStatus.Green : DoctorStatus.Yellow,
            Strings.T(value switch { true => "doctor.found", false => "doctor.none", _ => "doctor.unavailable" }));

        void AddList(string id, IReadOnlyList<string>? values, string noneKey = "doctor.none") => Add(id,
            values?.Count == 0 ? DoctorStatus.Green : DoctorStatus.Yellow,
            values is null ? Strings.T("doctor.unavailable") : values.Count == 0 ? Strings.T(noneKey) : string.Join(", ", values));
    }
}
