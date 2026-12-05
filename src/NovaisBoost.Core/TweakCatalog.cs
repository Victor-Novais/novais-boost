using System.Text.Json;
using System.Text.Json.Serialization;
using Json.Schema;

namespace NovaisBoost.Core;

public static class TweakCatalog
{
    private const string ResourcePrefix = "Tweaks.";
    private const string SchemaResource = ResourcePrefix + "tweak.schema.json";
    private static readonly Lazy<JsonSchema> Schema = new(() =>
        JsonSchema.Build(JsonElement.Parse(ReadResource(SchemaResource))));

    internal static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        AllowOutOfOrderMetadataProperties = true,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    private const string RepairPrefix = "Repairs.";

    /// <summary>The optimization catalog (data/tweaks). Repairs are loaded separately and never take part in the levels.</summary>
    public static IReadOnlyList<TweakDefinition> LoadEmbedded() => Load(ResourcePrefix);

    public static IReadOnlyList<TweakDefinition> LoadDynamicTemplates() => Load("DynamicTweaks.");
    internal static TweakDefinition LoadRadeonProfile() => Load("GpuTweaks.").Single();

    /// <summary>Repairs of changes left by other optimizers (data/repairs), same schema with category "Reparo".</summary>
    public static IReadOnlyList<TweakDefinition> LoadRepairs()
    {
        var repairs = Load(RepairPrefix);
        if (repairs.FirstOrDefault(repair => repair.Category != Repairs.Category || !repair.Id.StartsWith("repair-", StringComparison.Ordinal)) is { } wrong)
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.407af154526e0203", ((object?)(wrong.Id) ?? string.Empty), ((object?)(Repairs.Category) ?? string.Empty)));
        return repairs;
    }

    private static TweakDefinition[] Load(string prefix)
    {
        var names = typeof(TweakCatalog).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name != SchemaResource)
            .Order(StringComparer.Ordinal);
        var tweaks = names.Select(name => Parse(ReadResource(name), name[prefix.Length..])).ToArray();
        if (tweaks.Select(tweak => tweak.Id).Distinct(StringComparer.Ordinal).Count() != tweaks.Length)
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.3a8641cabe5e95f9"));
        return tweaks;
    }

    public static TweakDefinition Parse(string json, string source)
    {
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var result = Schema.Value.Evaluate(document.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
            if (!result.IsValid)
            {
                var locations = (result.Details ?? []).Where(detail => !detail.IsValid && detail.Errors?.Count > 0)
                    .Select(detail => detail.InstanceLocation.ToString()).Where(path => path.Length > 0)
                    .Distinct().Take(5);
                var fields = string.Join(", ", locations);
                throw new InvalidDataException(fields.Length == 0
                    ? global::NovaisBoost.Core.Strings.T("legacy.6f8a9b8eb9166e5d")
                    : global::NovaisBoost.Core.Strings.T("legacy.10b90296e1754ee3", ((object?)(fields) ?? string.Empty)));
            }

            var tweak = document.RootElement.Deserialize<TweakDefinition>(JsonOptions)!;
            if (tweak.Actions.Select(action => action.Identity).Distinct(StringComparer.OrdinalIgnoreCase).Count() != tweak.Actions.Length)
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.5b4be28fecb2968c"));
            foreach (var action in tweak.Actions.OfType<RegistryAction>())
            {
                action.Expected?.Validate();
                foreach (var accepted in action.Accept ?? [])
                    accepted.Validate();
            }
            return tweak;
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.187d2af2d0946c6f", ((object?)(source) ?? string.Empty), ((object?)((error.LineNumber ?? 0) + 1) ?? string.Empty), ((object?)(error.Path ?? "$") ?? string.Empty)), error);
        }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.083046e3d1a07ea1", ((object?)(source) ?? string.Empty), ((object?)(error.Message) ?? string.Empty)), error);
        }
    }

    private static string ReadResource(string name)
    {
        using var stream = typeof(TweakCatalog).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.32cdce886b3567a1", ((object?)(name) ?? string.Empty)));
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
