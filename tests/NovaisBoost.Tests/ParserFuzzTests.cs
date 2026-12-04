using System.Text;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

/// <summary>F40.4: seeded random inputs for every parser of outside data. Allowed outcome: a result, null or the documented exception; never a crash.</summary>
public sealed class ParserFuzzTests
{
    private const int Rounds = 400;

    private static byte[] Bytes(Random random, int max)
    {
        var buffer = new byte[random.Next(0, max)];
        random.NextBytes(buffer);
        return buffer;
    }

    private static string Text(Random random) => Encoding.UTF8.GetString(Bytes(random, 300));

    [Fact]
    public void WifiBuffersNeverThrow()
    {
        var random = new Random(31);
        for (var round = 0; round < Rounds; round++)
        {
            var data = Bytes(random, 900);
            _ = WifiAnalysis.ParseConnection(data);
            _ = WifiAnalysis.ParseBssList(data);
        }
    }

    [Fact]
    public void JsonParsersOnlyThrowTheirDocumentedException()
    {
        var random = new Random(32);
        for (var round = 0; round < Rounds; round++)
        {
            var text = Text(random);
            try { _ = Updates.Parse(text); }
            catch (Exception error) when (error is InvalidDataException or System.Text.Json.JsonException) { }
        }
    }

    [Fact]
    public void SettingsAndEvidenceParsersRejectGarbageCleanly()
    {
        var random = new Random(33);
        for (var round = 0; round < Rounds; round++)
        {
            var text = random.Next(3) == 0 ? "{" + Text(random) + "}" : Text(random);
            try { _ = AppSettings.Parse(text); }
            catch (InvalidDataException) { }
            try { _ = Community.ParseEvidence(text); }
            catch (System.Text.Json.JsonException) { }
        }
    }

    [Fact]
    public void PresentMonCsvReaderSurvivesRandomLines()
    {
        var random = new Random(34);
        for (var round = 0; round < 100; round++)
        {
            var csv = "Application,FrameTime,MsBetweenPresents\n" + string.Join("\n", Enumerable.Range(0, random.Next(0, 20)).Select(_ => Text(random).Replace('\n', ' ')));
            using var reader = new StringReader(csv);
            try { _ = FrameAnalysis.ReadPresentMonFrames(reader); }
            catch (Exception error) when (error is InvalidDataException or FormatException) { }
        }
    }
}
