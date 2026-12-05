using System.Globalization;
using System.Xml.Linq;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal static class ApplicationCrashEventParser
{
    public static GameCrashEvent? Parse(string xml, DateTimeOffset timestamp)
    {
        try
        {
            var document = XDocument.Parse(xml, LoadOptions.None);
            var eventId = document.Descendants().FirstOrDefault(element => element.Name.LocalName == "EventID")?.Value;
            if (!int.TryParse(eventId, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id is not (1000 or 1002))
                return null;

            var fields = document.Descendants().Where(element => element.Name.LocalName == "Data").ToArray();
            var namedFields = fields.Where(element => element.Attribute("Name") is not null)
                .GroupBy(element => element.Attribute("Name")!.Value, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First().Value.Trim(), StringComparer.OrdinalIgnoreCase);
            string? Field(params string[] names) => names.Select(name => namedFields.GetValueOrDefault(name))
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

            var path = Field("AppPath", "ApplicationPath", "ExeFileName") ??
                Positional(id == 1002 ? 5 : 10);
            var name = Field("AppName", "ApplicationName", "ProcessName") ?? Positional(0);
            if (string.IsNullOrWhiteSpace(path) && string.IsNullOrWhiteSpace(name))
                return null;
            return new GameCrashEvent(timestamp.ToUniversalTime(), path, name, id);

            string? Positional(int index) => fields.ElementAtOrDefault(index)?.Value.Trim() is { Length: > 0 } value ? value : null;
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
