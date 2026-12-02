using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class WindowsOutputTests
{
    private const string Scheme = "381b4222-f694-41f0-9685-ff5bb260df2e";

    [Theory]
    [InlineData("Power Scheme GUID: ", " (Balanced)\r\n", "Balanced")]
    [InlineData("GUID do Esquema de Energia: ", " (Equilibrado)", "Equilibrado")]
    [InlineData("Esquema (ativo): ", " (Plano (personalizado))   ", "Plano (personalizado)")]
    [InlineData("", "", Scheme)]
    public void PowerCfgParsesTheGuidAndOptionalPlanName(string prefix, string suffix, string expected)
    {
        var plan = WindowsHardwareProbe.ParsePowerPlan(prefix + Scheme + suffix);
        Assert.NotNull(plan);
        Assert.Equal(Guid.Parse(Scheme), plan.Id);
        Assert.Equal(expected, plan.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Erro: esquema indisponível (Equilibrado)")]
    public void PowerCfgRejectsOutputWithoutAGuid(string output) => Assert.Null(WindowsHardwareProbe.ParsePowerPlan(output));

    [Theory]
    [InlineData("Yes", "yes")]
    [InlineData("SIM", "yes")]
    [InlineData("Ja", "yes")]
    [InlineData("Oui", "yes")]
    [InlineData("Não", "no")]
    [InlineData("Nein", "no")]
    [InlineData("OFF", "no")]
    [InlineData("Legacy", "legacy")]
    public void BcdEditParsesLocalizedValues(string raw, string expected) =>
        Assert.Equal(expected, WindowsBcdStore.Parse($"identificador           {{current}}\r\nUsEpLaTfOrMcLoCk     {raw}  \r\n", "useplatformclock").Value);

    [Fact]
    public void BcdEditIgnoresAbsentAndMalformedEntries() =>
        Assert.Null(WindowsBcdStore.Parse("description   useplatformclock\r\nuseplatformclock\r\n", "useplatformclock").Value);

    [Theory]
    [InlineData("Receive Window Auto-Tuning Level : highlyrestricted", "autotuninglevel", "highlyrestricted")]
    [InlineData("Nível de Ajuste Automático da Janela de Recebimento : normal", "AUTOTUNINGLEVEL", "normal")]
    [InlineData("Receive-Side Scaling State : ENABLED  ", "rss", "enabled")]
    [InlineData("Estado de Dimensionamento no Lado de Recepção : disabled", "rss", "disabled")]
    [InlineData("Receive-Side Scaling State : unexpected", "rss", null)]
    [InlineData("Receive Segment Coalescing State : enabled", "rss", null)]
    [InlineData("Receive-Side Scaling State enabled", "rss", null)]
    [InlineData("Receive Window Auto-Tuning Level : normal", "nonsense", null)]
    public void NetshParsesOnlyKnownGlobalLabelsAndValues(string line, string setting, string? expected) =>
        Assert.Equal(expected, WindowsTcpSettings.ParseGlobal($"Parâmetros Globais TCP\r\n------\r\n  {line}\r\n", setting));
}
