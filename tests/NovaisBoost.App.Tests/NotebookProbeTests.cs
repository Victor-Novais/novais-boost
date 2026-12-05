using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class NotebookProbeTests
{
    [Fact]
    public void AcpiTemperatureMapsKelvinTenthsAndMissingValues()
    {
        Assert.Null(WindowsHardwareProbe.AcpiTemperatureCelsius(null));
        Assert.Equal(30.05, WindowsHardwareProbe.AcpiTemperatureCelsius(3032)!.Value, precision: 2);
    }

    [Fact]
    public void ThermalSummaryKeepsOnlyPlausibleReadingsAndSelectsTheMaximum()
    {
        var summary = WindowsHardwareProbe.MaxThermalStatus([null, -1, 0, 23, 150, 45]);

        Assert.Equal(new ThermalStatus(45, null, "MSAcpi_ThermalZoneTemperature"), summary);
        Assert.Null(WindowsHardwareProbe.MaxThermalStatus([]));
        Assert.Null(WindowsHardwareProbe.MaxThermalStatus([null, -2, 0, 151]));
    }

    [Fact]
    public void ManufacturerAdviceHandlesMissingDataAndProcessState()
    {
        var mode = new NotebookModeDefinition("Lenovo", ["LenovoVantage"], "Use o perfil Equilibrado.", "API oficial",
            "Use the Balanced profile.", "Official API");

        Assert.Null(WindowsHardwareProbe.ManufacturerAdvice(null, "Lenovo", "Legion", []));
        Assert.Null(WindowsHardwareProbe.ManufacturerAdvice(mode, null, "Legion", []));

        var running = WindowsHardwareProbe.ManufacturerAdvice(mode, "Lenovo Group", "Legion", ["lenovovantage"]);
        var unknown = WindowsHardwareProbe.ManufacturerAdvice(mode, "Lenovo Group", "Legion", []);
        var runningAdvice = Assert.IsType<ManufacturerModeAdvice>(running);
        var unknownAdvice = Assert.IsType<ManufacturerModeAdvice>(unknown);
        LocalizedAssert.Contains("está em execução", "is running", runningAdvice.Recommendation);
        LocalizedAssert.Contains("Use o perfil Equilibrado.", "Use the Balanced profile.", unknownAdvice.Recommendation);
        LocalizedAssert.Contains("estado exato", "exact profile state", unknownAdvice.Recommendation);
        Assert.False(runningAdvice.OfficialWriteApiAvailable);
    }

    [Fact]
    public void ManufacturerModeCatalogHasLocalizedRecommendationsAndSources()
    {
        foreach (var mode in DataCatalog.NotebookModes())
        {
            Assert.False(string.IsNullOrWhiteSpace(mode.RecommendationEn));
            Assert.False(string.IsNullOrWhiteSpace(mode.SourceEn));
            var expectedRecommendation = Assert.IsType<string>(mode.RecommendationEn);
            var expectedSource = Assert.IsType<string>(mode.SourceEn);
            var advice = Assert.IsType<ManufacturerModeAdvice>(WindowsHardwareProbe.ManufacturerAdvice(mode,
                mode.Manufacturer, null, [], Strings.English));
            Assert.Contains(expectedRecommendation, advice.Recommendation, StringComparison.Ordinal);
            Assert.Equal(expectedSource, advice.Source);
        }
    }

    [Fact]
    public void HybridGraphicsClassificationCoversSingleAndDualGpuLayouts()
    {
        var integrated = new GpuInfo("Intel Iris Xe", null, null, null, null);
        var discrete = new GpuInfo("NVIDIA GeForce RTX 4070", null, null, null, null);

        var none = WindowsHardwareProbe.ClassifyHybridGraphics([], []);
        var igpuOnly = WindowsHardwareProbe.ClassifyHybridGraphics([integrated], []);
        var dgpuOnly = WindowsHardwareProbe.ClassifyHybridGraphics([discrete], []);
        var unknown = WindowsHardwareProbe.ClassifyHybridGraphics([integrated, discrete], []);
        var onIntegrated = WindowsHardwareProbe.ClassifyHybridGraphics([integrated, discrete], ["Intel Iris Xe"]);
        var onDiscrete = WindowsHardwareProbe.ClassifyHybridGraphics([integrated, discrete], ["NVIDIA GeForce RTX 4070"]);

        Assert.False(none.IsHybrid);
        Assert.True(igpuOnly.HasIntegrated);
        Assert.False(igpuOnly.HasDiscrete);
        Assert.True(dgpuOnly.HasDiscrete);
        Assert.False(dgpuOnly.HasIntegrated);
        Assert.Equal(InternalDisplayPath.Unknown, unknown.InternalDisplay);
        Assert.Equal(InternalDisplayPath.Integrated, onIntegrated.InternalDisplay);
        Assert.Equal(InternalDisplayPath.Discrete, onDiscrete.InternalDisplay);
    }
}
