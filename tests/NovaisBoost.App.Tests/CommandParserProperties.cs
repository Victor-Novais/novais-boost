using FsCheck.Xunit;
using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class CommandParserProperties
{
    [Property(MaxTest = 250)]
    public void BcdeditRecognizesLocalizedBooleans(bool enabled, bool portuguese, string? suffix)
    {
        var value = (enabled, portuguese) switch
        {
            (true, true) => "SIM",
            (true, false) => "Yes",
            (false, true) => "Não",
            _ => "No"
        };
        var entry = $"useplatformclock  {value}\r\n" + suffix;
        Assert.Equal(enabled ? "yes" : "no", WindowsBcdStore.Parse(entry, "USEPLATFORMCLOCK").Value);
    }

    [Property(MaxTest = 200)]
    public void NetshReadsRecognizedLabelsAndNeverGuesses(bool enabled, bool portuguese, string? suffix)
    {
        var label = portuguese ? "Estado de Dimensionamento no Lado de Recepção" : "Receive-Side Scaling State";
        var value = enabled ? "enabled" : "disabled";
        Assert.Equal(value, WindowsTcpSettings.ParseGlobal($"{label} : {value.ToUpperInvariant()}\r\n{suffix}", "RSS"));
        Assert.Null(WindowsTcpSettings.ParseGlobal($"{label} : invalid\r\n{suffix}", "rss"));
        Assert.Null(WindowsTcpSettings.ParseGlobal(suffix ?? "", "unknown-setting"));
        _ = WindowsBcdStore.Parse(suffix ?? "", "useplatformclock");
        _ = WindowsTcpSettings.ParseGlobal(suffix ?? "", "autotuninglevel");
    }
}
