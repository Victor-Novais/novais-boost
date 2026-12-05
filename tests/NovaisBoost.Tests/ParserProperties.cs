using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using FsCheck.Xunit;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class ParserProperties
{
    [Property(MaxTest = 250)]
    public void PresentMonKeepsFiniteFramesInCaptureOrder(int[] timings, bool modernHeader)
    {
        var expected = timings.Select(value => 1 + ((uint)value % 100_000) / 1000d).ToArray();
        var rows = expected.Select(value => value.ToString("R", CultureInfo.InvariantCulture));
        using var csv = new StringReader((modernHeader ? "FrameTime" : "MsBetweenPresents") + "\nNaN\nInfinity\n" +
            string.Join("\ninvalid\n", rows));

        Assert.Equal(expected, FrameAnalysis.ReadPresentMonCsv(csv));
    }

    [Property(MaxTest = 150)]
    public void ArbitraryPresentMonTextIsParsedOrRejected(string? input)
    {
        using var csv = new StringReader(input ?? "");
        try
        {
            Assert.All(FrameAnalysis.ReadPresentMonFrames(csv), frame => Assert.True(double.IsFinite(frame.FrameTimeMs)));
        }
        catch (InvalidDataException)
        {
            using var header = new StringReader(input ?? "");
            var columns = header.ReadLine()?.Split(',').Select(value => value.Trim()) ?? [];
            Assert.DoesNotContain("FrameTime", columns);
            Assert.DoesNotContain("MsBetweenPresents", columns);
            Assert.DoesNotContain("msBetweenPresents", columns);
        }
    }

    [Property(MaxTest = 250)]
    public void SmbiosAndRecycleBinAcceptArbitraryBytes(byte[] bytes)
    {
        var original = bytes.ToArray();
        Assert.All(SmbiosMemory.Parse(bytes), module => Assert.NotNull(module));
        if (RecycleBin.DeletedAtUtc(bytes) is { } deleted)
            Assert.Equal(DateTimeKind.Utc, deleted.Kind);
        Assert.Equal(original, bytes);
    }

    [Property(MaxTest = 150)]
    public void RecycleBinValidHeadersRoundTrip(long input, bool versionTwo, byte[] suffix)
    {
        var maximum = DateTime.MaxValue.ToFileTimeUtc();
        var fileTime = (long)((ulong)input % (ulong)maximum) + 1;
        byte[] header = new byte[24 + suffix.Length];
        BinaryPrimitives.WriteInt64LittleEndian(header, versionTwo ? 2 : 1);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(16), fileTime);
        suffix.CopyTo(header, 24);

        Assert.Equal(DateTime.FromFileTimeUtc(fileTime), RecycleBin.DeletedAtUtc(header));
        Assert.Null(RecycleBin.DeletedAtUtc(header.AsSpan(0, 23)));
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(16), long.MaxValue);
        Assert.Null(RecycleBin.DeletedAtUtc(header));
    }

    [Property(MaxTest = 180)]
    public void AllGameFormatsChangeOnlyTheTargetAndRestoreOriginalBytes(int before, int after, int other, bool unicode)
    {
        var previous = before.ToString(CultureInfo.InvariantCulture);
        var expected = after.ToString(CultureInfo.InvariantCulture);
        var untouched = other.ToString(CultureInfo.InvariantCulture);
        Encoding encoding = unicode ? Encoding.Unicode : new UTF8Encoding(true);
        foreach (var format in Enum.GetValues<ConfigFormat>())
        {
            var source = ConfigFiles.Encode(Example(format, previous, untouched), encoding);
            var original = source.ToArray();
            var action = new ConfigFileAction("game", format, format == ConfigFormat.Ini ? "Video" : null, "fps", expected, []);
            var backup = ConfigFiles.Read(action, source);
            var changed = ConfigFiles.Compute(action, source, new ConfigFileState(true, expected));

            Assert.Equal(previous, backup.Value);
            Assert.Equal(expected, ConfigFiles.Read(action, changed).Value);
            var edited = ConfigFiles.Decode(changed).Text;
            if (format == ConfigFormat.Json)
                Assert.Equal(untouched, ConfigText.Get(format, edited, null, "other"));
            else
                Assert.Equal(Example(format, expected, untouched), edited);
            Assert.Equal(original, source);
            Assert.Equal(original, ConfigFiles.Compute(action, changed, backup));
        }
    }

    [Property(MaxTest = 150)]
    public void InvalidOrAmbiguousConfigNeverChangesInput(string? arbitrary)
    {
        foreach (var format in Enum.GetValues<ConfigFormat>())
        {
            var repeated = format == ConfigFormat.Json ? """{"fps":1,"fps":2}""" :
                Example(format, "1", "2") + Example(format, "2", "3");
            var action = new ConfigFileAction("game", format, format == ConfigFormat.Ini ? "Video" : null, "fps", "5", []);
            var current = ConfigFiles.Encode(repeated, Encoding.UTF8);
            var unchanged = current.ToArray();
            Assert.Throws<InvalidDataException>(() => ConfigFiles.Compute(action, current, new ConfigFileState(true, "5")));
            Assert.Equal(unchanged, current);
            current = Encoding.UTF8.GetBytes(arbitrary ?? "");
            unchanged = current.ToArray();
            try
            {
                var changed = ConfigFiles.Compute(action, current, new ConfigFileState(true, "5"));
                Assert.Equal("5", ConfigFiles.Read(action, changed).Value);
            }
            catch (InvalidDataException)
            {
            }
            Assert.Equal(unchanged, current);
        }
    }

    [Theory]
    [InlineData("Infinity")]
    [InlineData("NaN")]
    [InlineData("1e999")]
    public void JsonRejectsNumbersThatCannotBeWritten(string value) =>
        Assert.Throws<InvalidDataException>(() => ConfigText.Set(ConfigFormat.Json, """{"fps":1}""", null, "fps", value));

    [Fact]
    public void ConfigValuesCannotIntroduceUnrelatedSettingsOrReplaceAnObject()
    {
        var newline = Assert.Throws<InvalidDataException>(() => ConfigText.Set(ConfigFormat.Ini, "fps=1\n", null, "fps", "2\nother=3"));
        Assert.Contains(newline.Message, new[] { "A chave fps espera um valor em uma única linha.", "The fps key requires a single-line value." });
        Assert.Throws<InvalidDataException>(() => ConfigText.Set(ConfigFormat.KeyValue, "\"fps\" \"1\"\n", null, "fps", "2\" invalid"));
        Assert.Throws<InvalidDataException>(() => ConfigText.Set(ConfigFormat.Cfg, "fps 1\n", null, "fps", "2;other"));
        Assert.Equal("fps 2;other 3\n", ConfigText.Set(ConfigFormat.Cfg, "fps 1;other 3\n", null, "fps", "2"));
        Assert.Throws<InvalidDataException>(() => ConfigText.Set(ConfigFormat.Json, """{"fps":{"limit":1}}""", null, "fps", "2"));
    }

    [Fact]
    public void ConfigFailureExplainsTheCauseAndPlainUtf8RemainsWithoutBom()
    {
        byte[] valid = "fps=120"u8.ToArray();
        var (text, encoding) = ConfigFiles.Decode(valid);
        Assert.Equal("fps=120", text);
        Assert.Empty(encoding.GetPreamble());
        Assert.Throws<DecoderFallbackException>(() => ConfigFiles.Decode([0x80]));
        var action = new ConfigFileAction("game", ConfigFormat.Ini, null, "fps", "240", []);
        LocalizedAssert.Contains("não tinha valor", "had no value", Assert.Throws<InvalidDataException>(() =>
            ConfigFiles.Compute(action, valid, new ConfigFileState(true, null))).Message);
        var invalidJson = Assert.Throws<InvalidDataException>(() => ConfigText.Set(ConfigFormat.Json, """{"fps":1,"fps":2}""", null, "fps", "3"));
        Assert.Contains(invalidJson.Message, new[] { "JSON inválido ou com chaves duplicadas.", "JSON is invalid or contains duplicate keys." });
        var missing = Assert.Throws<InvalidDataException>(() => ConfigText.Set(ConfigFormat.Json, """{"other":1}""", null, "fps", "3"));
        LocalizedAssert.Contains("fps não existe no arquivo", "Key fps does not exist in the file", missing.Message);
        Assert.Contains("\n", ConfigText.Set(ConfigFormat.Json, """{"fps":1}""", null, "fps", "3"));
    }

    private static string Example(ConfigFormat format, string value, string other) => format switch
    {
        ConfigFormat.Ini => $"[Video]\r\nfps = {value}  \r\nother={other}\r\n",
        ConfigFormat.KeyValue => $"\"fps\" \"{value}\"\n\"other\" \"{other}\"\n",
        ConfigFormat.Cfg => $"fps \"{value}\" // keep\nother {other}\n",
        _ => $$"""{"fps":{{value}},"other":{{other}}}"""
    };
}
