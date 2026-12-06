using Microsoft.Diagnostics.Tracing;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class WlanAutoConfigTraceTests
{
    private static readonly GameDefinition Game = new("fixture-game", "Fixture Game", [@"C:\Games\game.exe"], "VAC", null, [], []);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(61)]
    public void CaptureRejectsDurationsOutsideTheReadOnlyWindow(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WlanAutoConfigTrace.Capture(TimeSpan.FromSeconds(seconds),
            [Game], new RecordingLog(), isElevated: () => false));
    }

    [Fact]
    public void CaptureRequiresElevationBeforeCreatingAnEtwSession()
    {
        var sessions = new FakeSessionFactory();
        var error = Assert.Throws<UnauthorizedAccessException>(() => WlanAutoConfigTrace.Capture(TimeSpan.FromSeconds(1),
            [Game], new RecordingLog(), sessions, () => false, _ => true));

        Assert.Contains(Strings.T("network.wlanElevationRequired"), error.Message);
        Assert.Equal(0, sessions.Starts);
    }

    [Fact]
    public void CaptureCountsOnlyCataloguedScanEventsDuringKnownGameAndKeepsTraceInMemory()
    {
        var obs = new GameDefinition("obs", "OBS", ["obs64.exe"], "nenhum", null, [], []);
        var session = new FakeSession();
        var sessions = new FakeSessionFactory(session);
        var log = new RecordingLog();
        HashSet<string>? observedNames = null;

        var report = WlanAutoConfigTrace.Capture(TimeSpan.FromSeconds(1), [Game, obs], log, sessions, () => true, names =>
        {
            observedNames = names;
            return true;
        });

        Assert.True(report.GameProcessObserved);
        Assert.Equal(2, report.ScansDuringGame);
        Assert.Equal("wifi-scan-during-game", Assert.Single(report.Findings).Id);
        Assert.Contains("game", observedNames!);
        Assert.DoesNotContain("obs64", observedNames!);
        Assert.StartsWith("NOVAIS boost WLAN ", sessions.SessionName);
        Assert.Equal(WlanScanAccumulator.ProviderId, session.ProviderId);
        Assert.Equal(TraceEventLevel.Verbose, session.Level);
        Assert.Equal(0x2000000000000004UL, session.Keywords);
        Assert.Equal(1, session.ProcessCalls);
        Assert.Equal(1, session.StopCalls);
        Assert.Equal(1, session.DisposeCalls);
        Assert.Contains(log.Messages, message => message.Contains("sem salvar arquivo ETL", StringComparison.Ordinal));
        Assert.Contains(log.Messages, message => message.Contains("2 evento(s)", StringComparison.Ordinal));
    }

    [Fact]
    public void CaptureDoesNotReportScanEventsWhenTheKnownGameIsNotRunning()
    {
        var session = new FakeSession { EmitMatchingEvent = true };
        var report = WlanAutoConfigTrace.Capture(TimeSpan.FromSeconds(1), [Game], new RecordingLog(),
            new FakeSessionFactory(session), () => true, _ => false);

        Assert.False(report.GameProcessObserved);
        Assert.Equal(0, report.ScansDuringGame);
        Assert.Empty(report.Findings);
    }

    private sealed class FakeSessionFactory(FakeSession? session = null) : IWlanTraceSessionFactory
    {
        public int Starts { get; private set; }
        public string SessionName { get; private set; } = "";
        public IWlanTraceSession Start(string sessionName)
        {
            Starts++;
            SessionName = sessionName;
            return session ?? new FakeSession();
        }
    }

    private sealed class FakeSession : IWlanTraceSession
    {
        public event Action<Guid, int, double>? EventReceived;
        public bool EmitMatchingEvent { get; init; }
        public Guid ProviderId { get; private set; }
        public TraceEventLevel Level { get; private set; }
        public ulong Keywords { get; private set; }
        public int ProcessCalls { get; private set; }
        public int StopCalls { get; private set; }
        public int DisposeCalls { get; private set; }

        public void EnableProvider(Guid providerId, TraceEventLevel level, ulong keywords)
        {
            ProviderId = providerId;
            Level = level;
            Keywords = keywords;
        }

        public void Process()
        {
            ProcessCalls++;
            if (EmitMatchingEvent)
            {
                EventReceived?.Invoke(WlanScanAccumulator.ProviderId, WlanScanAccumulator.ScanRequestEventId, 1_000);
                return;
            }
            EventReceived?.Invoke(WlanScanAccumulator.ProviderId, WlanScanAccumulator.ScanRequestEventId, 1_000);
            EventReceived?.Invoke(WlanScanAccumulator.ProviderId, 7, 1_100);
            EventReceived?.Invoke(Guid.Empty, WlanScanAccumulator.ScanRequestEventId, 1_200);
            EventReceived?.Invoke(WlanScanAccumulator.ProviderId, WlanScanAccumulator.ScanRequestEventId, 1_300);
        }

        public void Stop() => StopCalls++;
        public void Dispose() => DisposeCalls++;
    }

    private sealed class RecordingLog : IActionLog
    {
        public List<string> Messages { get; } = [];
        public void Info(string message) => Messages.Add(message);
        public void Warning(string message) => Messages.Add(message);
        public void Error(string message) => Messages.Add(message);
    }
}
