using System.Buffers.Binary;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class NetworkRuntimeTests
{
    [Fact]
    public void AudioRateDifferenceIsInformationalAndOnlyShownForStreamingSoftware()
    {
        var audio = new AudioFormatReport(
            new(AudioEndpointRole.Render, 48_000, 2, 32, 24, "EXTENSIBLE", 10, 3),
            new(AudioEndpointRole.Capture, 44_100, 1, 24, 24, "PCM", 10, 3));
        Assert.Empty(AudioFormatAnalysis.Evaluate(audio, streamingSoftwareRunning: false));
        var finding = Assert.Single(AudioFormatAnalysis.Evaluate(audio, streamingSoftwareRunning: true));
        Assert.Equal(("audio-format-mismatch", Severity.Info, FindingCategory.Audio), (finding.Id, finding.Severity, finding.Category));
        Assert.Contains("48", finding.Detail);
        Assert.Contains("44", finding.Detail);
        Assert.False(string.IsNullOrWhiteSpace(finding.Recommendation));
    }

    [Fact]
    public void AudioMetricKeepsMissingEndpointsUnavailableAndReportsWavesFormat()
    {
        Assert.Equal(MetricQuality.Unavailable, ExistingMetrics.Audio(null, DateTimeOffset.UnixEpoch).Quality);
        var report = new AudioFormatReport(new(AudioEndpointRole.Render, 48_000, 2, 32, 24, "EXTENSIBLE", 10, 3), null);
        var sample = ExistingMetrics.Audio(report, DateTimeOffset.UnixEpoch);
        Assert.Equal("AU-01", sample.MetricId);
        Assert.Equal(MetricQuality.Measured, sample.Quality);
        Assert.Contains(Strings.T("audio.render"), sample.Text!);
        Assert.Contains("48", sample.Text!);
        Assert.Contains(Strings.T("audio.unavailable", Strings.T("audio.capture")), sample.Text!);
    }

    [Fact]
    public void DiagnosticAddsAudioMismatchOnlyWhenStreamingProcessWasObserved()
    {
        var audio = new AudioFormatReport(
            new(AudioEndpointRole.Render, 48_000, 2, 32, 24, "EXTENSIBLE", 10, 3),
            new(AudioEndpointRole.Capture, 44_100, 1, 24, 24, "PCM", 10, 3));
        var basePc = DiagnosticsTests.HealthyPc();
        var withoutStreamer = basePc with { Deep = new DeepInfo(Audio: audio) };
        Assert.DoesNotContain(Diagnostics.Evaluate(withoutStreamer, DiagnosticsTests.Today).Findings,
            finding => finding.Id == "audio-format-mismatch");
        var withStreamer = basePc with { Deep = new DeepInfo(Audio: audio, StreamingSoftwareRunning: true) };
        Assert.Contains(Diagnostics.Evaluate(withStreamer, DiagnosticsTests.Today).Findings,
            finding => finding.Id == "audio-format-mismatch");
    }

    [Fact]
    public void StunParserDecodesXorMappedIpv4AndIpv6Endpoints()
    {
        var transaction = Enumerable.Range(1, 12).Select(value => (byte)value).ToArray();
        var ipv4 = BuildResponse(transaction, [0x00, 0x20, 0x00, 0x08, 0x00, 0x01, 0x33, 0x26, 0x20, 0x10, 0xA7, 0x46]);
        Assert.True(StunMessageCodec.TryParseMappedEndpoint(ipv4, transaction, out var parsed4));
        Assert.Equal(new StunMappedEndpoint("1.2.3.4", 0x1234), parsed4);

        var ipv6Address = System.Net.IPAddress.Parse("2001:db8::1234").GetAddressBytes();
        var attribute = new byte[24];
        attribute[0] = 0x00;
        attribute[1] = 0x20;
        attribute[2] = 0x00;
        attribute[3] = 0x14;
        attribute[4] = 0x00;
        attribute[5] = 0x02;
        attribute[6] = 0x33;
        attribute[7] = 0x26;
        for (var index = 0; index < ipv6Address.Length; index++)
            attribute[8 + index] = (byte)(ipv6Address[index] ^ (index < 4 ? new byte[] { 0x21, 0x12, 0xA4, 0x42 }[index] : transaction[index - 4]));
        var ipv6 = BuildResponse(transaction, attribute);
        Assert.True(StunMessageCodec.TryParseMappedEndpoint(ipv6, transaction, out var parsed6));
        Assert.Equal(new StunMappedEndpoint("2001:db8::1234", 0x1234), parsed6);
    }

    [Fact]
    public void StunParserRejectsWrongTransactionCookieAndMalformedAttributes()
    {
        var transaction = new byte[12];
        var valid = BuildResponse(transaction, [0x00, 0x20, 0x00, 0x08, 0x00, 0x01, 0x33, 0x26, 0x20, 0x10, 0xA7, 0x46]);
        var otherTransaction = new byte[12];
        otherTransaction[0] = 1;
        Assert.False(StunMessageCodec.TryParseMappedEndpoint(valid, otherTransaction, out _));

        var wrongCookie = (byte[])valid.Clone();
        wrongCookie[4] ^= 1;
        Assert.False(StunMessageCodec.TryParseMappedEndpoint(wrongCookie, transaction, out _));

        var malformed = (byte[])valid.Clone();
        BinaryPrimitives.WriteUInt16BigEndian(malformed.AsSpan(22), 40);
        Assert.False(StunMessageCodec.TryParseMappedEndpoint(malformed, transaction, out _));
        Assert.False(StunMessageCodec.TryParseMappedEndpoint(valid.AsSpan(0, valid.Length - 1), transaction, out _));
    }

    [Fact]
    public void StunParserFallsBackToMappedAddressAndChecksSuccessType()
    {
        var transaction = Enumerable.Repeat((byte)0xAA, 12).ToArray();
        var response = BuildResponse(transaction, [0x00, 0x01, 0x00, 0x08, 0x00, 0x01, 0x13, 0x88, 192, 0, 2, 5]);
        Assert.True(StunMessageCodec.TryParseMappedEndpoint(response, transaction, out var parsed));
        Assert.Equal(new StunMappedEndpoint("192.0.2.5", 5000), parsed);
        response[1] = 0x02;
        Assert.False(StunMessageCodec.TryParseMappedEndpoint(response, transaction, out _));
    }

    [Fact]
    public void WlanAccumulatorCountsOnlyExactProviderEventDuringKnownGame()
    {
        var accumulator = new WlanScanAccumulator();
        accumulator.Add(WlanScanAccumulator.ProviderId, WlanScanAccumulator.ScanRequestEventId, true, 500_000);
        accumulator.Add(Guid.NewGuid(), WlanScanAccumulator.ScanRequestEventId, true, 600_000);
        accumulator.Add(WlanScanAccumulator.ProviderId, 99, true, 700_000);
        accumulator.Add(WlanScanAccumulator.ProviderId, WlanScanAccumulator.ScanRequestEventId, false, 800_000);
        accumulator.Add(WlanScanAccumulator.ProviderId, WlanScanAccumulator.ScanRequestEventId, true, 21_000_000);

        var report = accumulator.Build(TimeSpan.FromSeconds(20));
        Assert.True(report.GameProcessObserved);
        Assert.Equal(1, report.ScansDuringGame);
        Assert.Equal("wifi-scan-during-game", Assert.Single(report.Findings).Id);
        Assert.Equal(1, ExistingMetrics.WlanScans(report, DateTimeOffset.UnixEpoch).Value);
    }

    [Fact]
    public void WlanAccumulatorLeavesMetricUnavailableWhenNoKnownGameWasObserved()
    {
        var accumulator = new WlanScanAccumulator();
        accumulator.Add(WlanScanAccumulator.ProviderId, WlanScanAccumulator.ScanRequestEventId, false, 100_000);
        var report = accumulator.Build(TimeSpan.FromSeconds(20));
        Assert.False(report.GameProcessObserved);
        Assert.Equal(0, report.ScansDuringGame);
        Assert.Empty(report.Findings);
        Assert.Equal(MetricQuality.Unavailable, ExistingMetrics.WlanScans(report, DateTimeOffset.UnixEpoch).Quality);
    }

    [Fact]
    public void NatMetricDoesNotStoreThePublicMappedEndpoint()
    {
        var endpoint = new StunMappedEndpoint("203.0.113.12", 45678);
        var sample = ExistingMetrics.NatUpnp(new(new UpnpNatSnapshot(true, 3), endpoint, true), DateTimeOffset.UnixEpoch);
        Assert.Equal("NW-11", sample.MetricId);
        Assert.Contains("3", sample.Text!);
        Assert.DoesNotContain(endpoint.Address, sample.Text!);
        Assert.Equal(MetricQuality.Measured, sample.Quality);
    }

    [Theory]
    [InlineData(false, null, false, MetricQuality.Unavailable)]
    [InlineData(true, 0, false, MetricQuality.Measured)]
    [InlineData(false, null, true, MetricQuality.Measured)]
    public void NatMetricAvailabilityMatchesObservedSources(bool upnpAvailable, int? count, bool stunQueried, MetricQuality quality)
    {
        var report = new NatUpnpReport(new(upnpAvailable, count), null, stunQueried);
        Assert.Equal(quality, ExistingMetrics.NatUpnp(report, DateTimeOffset.UnixEpoch).Quality);
    }

    private static byte[] BuildResponse(byte[] transaction, byte[] attribute)
    {
        var message = new byte[20 + attribute.Length];
        BinaryPrimitives.WriteUInt16BigEndian(message, 0x0101);
        BinaryPrimitives.WriteUInt16BigEndian(message.AsSpan(2), (ushort)attribute.Length);
        BinaryPrimitives.WriteUInt32BigEndian(message.AsSpan(4), 0x2112A442);
        transaction.CopyTo(message, 8);
        attribute.CopyTo(message, 20);
        return message;
    }
}
