using System.Text.RegularExpressions;

namespace NovaisBoost.Core;

public sealed record BiosPlatform(string Socket, string ModelPattern);
public sealed record BiosMenu(string Socket, Uri Source, Dictionary<string, string> Paths);
public sealed record BiosVendor(string Name, string[] Aliases, BiosMenu[] Menus);

/// <summary>Example firmware menu paths, selected only when the board manufacturer and chipset are known.</summary>
public sealed record BiosGuides(BiosPlatform[] Platforms, BiosVendor[] Vendors)
{
    public BiosMenu? For(BoardInfo? board)
    {
        if (board is null || string.IsNullOrWhiteSpace(board.Product))
            return null;

        var vendor = Vendors.SingleOrDefault(item => item.Aliases.Contains(board.Manufacturer.Trim(), StringComparer.OrdinalIgnoreCase));
        if (vendor is null)
            return null;

        var matches = Platforms.Where(item => Regex.IsMatch(board.Product, item.ModelPattern,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(50))).Take(2).ToArray();
        return matches.Length == 1 ? vendor.Menus.SingleOrDefault(menu => menu.Socket == matches[0].Socket) : null;
    }
}
