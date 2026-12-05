using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class WasapiAudioTests
{
    [Fact]
    public void WasapiReaderRequestsDefaultRenderAndCaptureWithoutStartingStreams()
    {
        var provider = new ReplayWasapiAudio();
        var report = new WasapiAudioDiagnostics(provider).Read();

        Assert.Equal([AudioEndpointRole.Render, AudioEndpointRole.Capture], provider.Roles);
        Assert.NotNull(report.Render);
        Assert.NotNull(report.Capture);
        Assert.Equal(48_000, report.Render.SampleRateHz);
        Assert.Equal(44_100, report.Capture.SampleRateHz);
    }

    [Fact]
    public void WasapiEndpointFailureDoesNotHideOtherDirection()
    {
        var provider = new ReplayWasapiAudio { FailCapture = true };
        var report = new WasapiAudioDiagnostics(provider).Read();

        Assert.NotNull(report.Render);
        Assert.Null(report.Capture);
        Assert.Equal(2, provider.Roles.Count);
    }

    private sealed class ReplayWasapiAudio : IWasapiAudioProvider
    {
        public List<AudioEndpointRole> Roles { get; } = [];
        public bool FailCapture { get; init; }

        public AudioEndpointFormat? ReadDefault(AudioEndpointRole role)
        {
            Roles.Add(role);
            if (role == AudioEndpointRole.Capture && FailCapture)
                throw new InvalidOperationException("fixture endpoint unavailable");
            return role == AudioEndpointRole.Render
                ? new AudioEndpointFormat(role, 48_000, 2, 32, 24, "EXTENSIBLE", 10, 3)
                : new AudioEndpointFormat(role, 44_100, 1, 24, 24, "PCM", 10, 3);
        }
    }
}
