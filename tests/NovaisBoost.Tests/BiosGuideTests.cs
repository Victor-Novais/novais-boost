using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class BiosGuideTests
{
    [Theory]
    [InlineData("ASUSTeK COMPUTER INC.", "PRIME B550M-A", "AM4")]
    [InlineData("ASUS", "PROART X670E-CREATOR", "AM5")]
    [InlineData("ASUS", "PRIME B760M-A", "LGA1700")]
    [InlineData("ASUS", "PRIME Z890-P", "LGA1851")]
    [InlineData("Micro-Star International Co., Ltd.", "MAG B550 TOMAHAWK", "AM4")]
    [InlineData("MSI", "MAG B650 TOMAHAWK", "AM5")]
    [InlineData("MSI", "PRO Z690-A", "LGA1700")]
    [InlineData("MSI", "PRO Z890-A", "LGA1851")]
    [InlineData("Gigabyte Technology Co., Ltd.", "X570 AORUS PRO", "AM4")]
    [InlineData("Gigabyte", "X870E AORUS MASTER", "AM5")]
    [InlineData("Gigabyte", "B660M DS3H", "LGA1700")]
    [InlineData("Gigabyte", "B860M DS3H", "LGA1851")]
    [InlineData("ASRock", "B550 Taichi", "AM4")]
    [InlineData("ASRock", "B650 Rock WiFi 7", "AM5")]
    [InlineData("ASRock", "Z690 Taichi", "LGA1700")]
    [InlineData("ASRock", "Z890 Taichi", "LGA1851")]
    public void KnownBrandAndChipsetFindManualPaths(string maker, string board, string socket)
    {
        var menu = Assert.IsType<BiosMenu>(DataCatalog.Bios().For(new BoardInfo(maker, board, "", null)));
        Assert.Equal(socket, menu.Socket);
        Assert.Equal(Uri.UriSchemeHttps, menu.Source.Scheme);
        foreach (var key in new[] { "memory", "rebar", "above4g", "igpu", "cstates" })
            Assert.Contains(">", menu.Paths[key]);
        Assert.Equal(socket.StartsWith("AM", StringComparison.Ordinal), menu.Paths.ContainsKey("pbo"));
    }

    [Theory]
    [InlineData("Contoso", "B650M")]
    [InlineData("ASUS", "B6500")]
    [InlineData("ASUS", "B650 Z890")]
    [InlineData("ASUS", "Unknown")]
    public void MissingOrAmbiguousHardwareHasNoFirmwarePaths(string maker, string board) =>
        Assert.Null(DataCatalog.Bios().For(new BoardInfo(maker, board, "", null)));
}
