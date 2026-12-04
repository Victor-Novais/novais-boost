using System.Text.RegularExpressions;

namespace NovaisBoost.Core;

public sealed record DriverHint(string Prefix, string Text, Uri Source);

public sealed record DriverRelease(GpuVendor Vendor, string Product, Version Version, DateOnly CheckedOn, Uri Source,
    Uri Downloads, Uri Install);
public sealed record DriverAdvice(GpuInfo Gpu, DriverRelease Reference, Version? Installed, bool Comparable)
{
    public int? Comparison => Comparable ? Installed?.CompareTo(Reference.Version) : null;
}

public static class DriverGuides
{
    public static DriverAdvice? For(GpuInfo gpu, OsInfo os, IEnumerable<DriverRelease> releases)
    {
        var reference = releases.SingleOrDefault(item => item.Vendor == gpu.Vendor);
        if (reference is null)
            return null;

        var installed = InstalledVersion(gpu);
        var comparable = os.FormFactor == FormFactor.Desktop && WindowsSupport.Level(int.TryParse(os.Build, out var build) ? build : 0)
            == WindowsSupportLevel.Full && gpu.IsDiscrete &&
            Regex.IsMatch(gpu.Name, reference.Product, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50));
        return new(gpu, reference, installed, comparable);
    }

    internal static Version? InstalledVersion(GpuInfo gpu)
    {
        if (!Version.TryParse(gpu.DriverVersion, out var version) || version.Revision < 0)
            return null;
        if (gpu.Vendor != GpuVendor.Nvidia)
            return version;

        // Windows' NVIDIA version embeds the published five digits at the end of its last two components.
        if (version.Revision > 9999)
            return null;
        var published = (version.Build % 10) * 10_000 + version.Revision;
        return new Version(published / 100, published % 100);
    }
}
