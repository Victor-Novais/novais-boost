using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class CpuCatalogTests
{
    [Fact]
    public void ClassifiesEveryPublishedModelInWindowsBrandStrings()
    {
        var families = DataCatalog.Cpus();
        var entries = families.SelectMany(family => family.Models.Select(model => (family, model))).ToArray();
        Assert.True(entries.Length >= 300);
        Assert.Equal(entries.Length, entries.Select(item => item.model).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(["AMD", "Intel", "Qualcomm"], families.Select(family => family.Vendor).Distinct().Order());

        foreach (var (family, model) in entries)
        {
            var display = family.Vendor switch
            {
                "Intel" => model.Replace("Intel Core", "Intel(R) Core(TM)", StringComparison.Ordinal) + " CPU @ 2.80GHz",
                "AMD" => model + " 8-Core Processor",
                _ => "Snapdragon(R) Windows SoC " + model.Replace("-", "", StringComparison.Ordinal)
            };
            var match = Assert.IsType<CpuModelMatch>(CpuCatalog.Embedded.Match(display));
            Assert.Equal(model, match.Model);
            Assert.Equal(family.Family, match.Family);
            Assert.Equal(family.Source, match.Source);
            Assert.Contains(family.BiosNote, Strings.Keys(Strings.Portuguese));
            Assert.Contains(family.BiosNote, Strings.Keys(Strings.English));
        }
    }

    [Theory]
    [InlineData("AMD Ryzen 7 1800X", ExpectedCpuTopology.CacheDomains, false, false)]
    [InlineData("AMD Ryzen 9 9950X3D", ExpectedCpuTopology.AsymmetricCache, true, true)]
    [InlineData("AMD Ryzen 9 9950X3D2 Dual Edition", ExpectedCpuTopology.StackedCache, true, true)]
    [InlineData("AMD Ryzen 7 8700G", ExpectedCpuTopology.Uniform, false, true)]
    [InlineData("AMD Ryzen 5 8500G", ExpectedCpuTopology.Hybrid, false, true)]
    [InlineData("AMD Ryzen AI 9 HX 370", ExpectedCpuTopology.Hybrid, false, true)]
    [InlineData("12th Gen Intel(R) Core(TM) i5-12400F", ExpectedCpuTopology.Uniform, false, false)]
    [InlineData("Intel(R) Core(TM) Ultra 7 Processor 258V", ExpectedCpuTopology.Hybrid, false, true)]
    [InlineData("Intel Core Ultra 9 285H", ExpectedCpuTopology.Hybrid, false, true)]
    [InlineData("Snapdragon X Elite - X1E78100 - Qualcomm Oryon CPU", ExpectedCpuTopology.Uniform, false, true)]
    public void PreservesModelFeatures(string name, ExpectedCpuTopology topology, bool x3d, bool integratedGraphics)
    {
        var match = Assert.IsType<CpuModelMatch>(new CpuInfo(name, "", 0, 0, 0).Classification);
        Assert.Equal(topology, match.ExpectedTopology);
        Assert.Equal(x3d, match.X3d);
        Assert.Equal(integratedGraphics, match.IntegratedGraphics);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("AMD Ryzen 9 9950X3D27")]
    [InlineData("AMD Ryzen 7 8700G AMD Ryzen 9 9950X3D")]
    public void UnknownAndConflictingModelsAreUnclassified(string? name) =>
        Assert.Null(CpuCatalog.Embedded.Match(name));

    [Fact]
    public void RejectsDuplicateModelsAndIncompleteMetadata()
    {
        var family = DataCatalog.Cpus()[0];
        Assert.Throws<InvalidDataException>(() => new CpuCatalog([family, family]));
        Assert.Throws<InvalidDataException>(() => new CpuCatalog([family with { Models = [] }]));
        Assert.Throws<InvalidDataException>(() => new CpuCatalog([family with { Models = ["??"] }]));
        Assert.Throws<InvalidDataException>(() => new CpuCatalog([family with { Source = new Uri("/unknown", UriKind.Relative) }]));
    }
}
