using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class MemoryPartNumberTests
{
    [Theory]
    [InlineData("Corsair", "CMK32GX5M2B5200C40", 40)]
    [InlineData("Corsair", "CMH32GX5M2B6000C30", 30)]
    [InlineData("Kingston", "KF560C30BB-16", 30)]
    [InlineData("Kingston", "KVR48U40BS8-16", 40)]
    [InlineData("G.Skill", "F5-6000J3038F16GX2-TZ5RK", 30)]
    [InlineData("", "F4-3600C16D-16GTZNC", 16)]
    [InlineData("Crucial", "CT16G56C46U5.M8A1", 46)]
    [InlineData("TeamGroup", "FF3D532G6000HC38ADC01", 38)]
    public void NominalCasLatencyComesFromThePartNumber(string maker, string part, int expected) =>
        Assert.Equal(expected, MemoryPartNumbers.NominalCasLatency(maker, part));

    [Theory]
    [InlineData("Samsung", "M425R2GA3BB0-CQKOD")]
    [InlineData("SK Hynix", "HMCG78AGBUA081N")]
    [InlineData("Corsair", "")]
    [InlineData("Corsair", null)]
    [InlineData("Corsair", "CMK32GX5M2B5200C99")]
    public void UnknownPartNumbersHaveNoLatency(string maker, string? part) => Assert.Null(MemoryPartNumbers.NominalCasLatency(maker, part));

    [Fact]
    public void MemoryModulesWithTheSameSlotNameStayApart()
    {
        var pc = DiagnosticsTests.HealthyPc() with
        {
            Memory = new MemoryInfo(32L << 30, 20L << 30,
            [
                new MemoryModule("DIMM 1", 16L << 30, 4800, 5200, MemoryKind.Ddr5, "Corsair", "CMK32GX5M2B5200C40", "P0 CHANNEL A") { Ranks = 1 },
                new MemoryModule("DIMM 1", 16L << 30, 4800, 5200, MemoryKind.Ddr5, "Corsair", "CMK32GX5M2B5200C40", "P0 CHANNEL B") { Ranks = 2 }
            ])
        };
        var samples = ExistingMetrics.Hardware(pc, "X64").ToArray();
        Assert.Equal(["P0 CHANNEL A / DIMM 1", "P0 CHANNEL B / DIMM 1"], samples.Where(sample => sample.MetricId == "RM-06").Select(sample => sample.Dimension));
        Assert.Equal([1d, 2d], samples.Where(sample => sample.MetricId == "RM-14").Select(sample => sample.Value!.Value));
        Assert.All(samples.Where(sample => sample.MetricId == "RM-08"), sample =>
        {
            Assert.Equal(40, sample.Value);
            Assert.Equal(MetricQuality.Estimated, sample.Quality);
        });
    }

    [Fact]
    public void SmbiosAttributesCarryTheRankCount()
    {
        var data = new byte[0x28];
        data[0] = 17;
        data[1] = 0x28;
        data[0x0C] = 0x00;
        data[0x0D] = 0x40;
        data[0x12] = 34;
        data[0x1B] = 0x02;
        var raw = new byte[8 + data.Length + 2];
        BitConverter.TryWriteBytes(raw.AsSpan(4), data.Length + 2);
        data.CopyTo(raw, 8);
        var module = Assert.Single(SmbiosMemory.Parse(raw));
        Assert.Equal(2, module.Ranks);
        data[0x1B] = 0;
        data.CopyTo(raw, 8);
        Assert.Null(Assert.Single(SmbiosMemory.Parse(raw)).Ranks);
    }
}
