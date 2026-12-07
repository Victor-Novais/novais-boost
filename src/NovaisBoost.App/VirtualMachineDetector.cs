namespace NovaisBoost.App;

internal static class VirtualMachineDetector
{
    internal static bool IsSupported(string? manufacturer, string? model)
    {
        if (string.IsNullOrWhiteSpace(manufacturer) || string.IsNullOrWhiteSpace(model))
            return false;

        var maker = manufacturer.Trim();
        var product = model.Trim();
        if ((Contains(maker, "VMware") && Contains(product, "VMware")) || Contains(product, "VMware Virtual Platform"))
            return true;
        if ((Contains(maker, "Oracle") || Contains(maker, "innotek")) && Contains(product, "VirtualBox"))
            return true;

        return (Contains(maker, "Microsoft Corporation") || Contains(maker, "Microsoft")) &&
            (Contains(product, "Virtual Machine") || Contains(product, "Windows Sandbox") || Contains(product, "Virtual Sandbox"));
    }

    internal static bool Detect()
    {
        try
        {
            var identity = Wmi.Within(() => Wmi.Query(
                "SELECT Manufacturer, Model FROM Win32_ComputerSystem",
                item => (Manufacturer: item["Manufacturer"] as string, Model: item["Model"] as string),
                timeout: TimeSpan.FromSeconds(2)).FirstOrDefault(), TimeSpan.FromSeconds(3));
            return IsSupported(identity.Manufacturer, identity.Model);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return false;
        }
    }

    private static bool Contains(string value, string part) => value.Contains(part, StringComparison.OrdinalIgnoreCase);
}
