using System.Text.Json;
using System.Text.Json.Serialization;

namespace NovaisBoost.Core;

/// <summary>Canonical JSON representation of a run report.</summary>
public static class RunReportJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string Serialize(RunReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return JsonSerializer.Serialize(report, Options);
    }

    internal static JsonSerializerOptions SerializerOptions => Options;
}
