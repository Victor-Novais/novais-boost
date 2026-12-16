using System.ComponentModel;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class DistributionFlowTests
{
    [Fact]
    public void TrustedUpdateReplacesTheFixtureAndRollbackRestoresThePreviousBytes()
    {
        using var fixture = new MenuFixture();
        var source = Package(fixture);
        var service = fixture.Create([], configure: runtime => runtime with { UpdateSystem = source });
        var updater = service.Updater;
        Assert.False(updater.Rollback(fixture));
        var offer = Assert.IsType<UpdateManifest>(updater.Check(fixture));
        Assert.Equal("99.0.0", offer.Version);

        updater.Install(offer, fixture);
        Assert.Equal("new fixture", File.ReadAllText(source.CurrentExecutable!));
        Assert.Equal("previous fixture", File.ReadAllText(Path.Combine(fixture.Directory, "NOVAIS boost.anterior.exe")));
        Assert.Equal(offer.Url, Assert.Single(source.Downloads));
        Assert.True(updater.Rollback(fixture));
        Assert.Equal("previous fixture", File.ReadAllText(source.CurrentExecutable!));
        Assert.False(File.Exists(source.CurrentExecutable + ".troca"));
    }

    [Theory]
    [InlineData("hash")]
    [InlineData("trust")]
    [InlineData("publisher")]
    public void UpdateVerificationFailureKeepsTheInstalledFixtureIntact(string fail)
    {
        using var fixture = new MenuFixture();
        var source = Package(fixture);
        var updater = new Updater(source);
        var offer = Assert.IsType<UpdateManifest>(updater.Check(fixture));
        if (fail == "hash")
            offer = offer with { Sha256 = new string('0', 64) };
        if (fail == "trust")
            source.Trusted = false;
        if (fail == "publisher")
            source.OfferedPublisher = "Other publisher";

        var message = Assert.Throws<InvalidDataException>(() => updater.Install(offer, fixture)).Message;
        switch (fail)
        {
            case "trust": LocalizedAssert.Contains("assinatura digital", "Authenticode signature", message); break;
            case "hash": LocalizedAssert.Contains("SHA256", "SHA-256", message); break;
            case "publisher": LocalizedAssert.Contains("mesmo autor", "same publisher", message); break;
        }
        Assert.Equal("previous fixture", File.ReadAllText(source.CurrentExecutable!));
        Assert.Single(Directory.GetFiles(fixture.Directory));
    }

    [Fact]
    public void UpdateCheckHandlesMalformedManifestAndNeverReplacesTheDotnetHost()
    {
        using var fixture = new MenuFixture();
        var source = Package(fixture);
        var updater = new Updater(source);
        var offer = Assert.IsType<UpdateManifest>(updater.Check(fixture));
        source.RawManifest = "{partial";
        Assert.Null(updater.Check(fixture));
        Assert.Contains(fixture.Messages, message => message.Contains("Atualização:", StringComparison.Ordinal));
        source.CurrentExecutable = Path.Combine(fixture.Directory, "dotnet.exe");
        Assert.Contains(Strings.T("legacy.3c2def5fa1c317d7"), Assert.Throws<InvalidOperationException>(() => updater.Install(offer, fixture)).Message);
        Assert.Empty(source.Downloads);
    }

    [Theory]
    [InlineData(true, "S", false)]
    [InlineData(false, "N", true)]
    public void UninstallUsesExplicitChoicesAndKeepsAnActivePowerPlan(bool active, string answer, bool deletedPlan)
    {
        using var fixture = new MenuFixture();
        var scheduler = new ViewFlowTests.Scheduler();
        scheduler.Register(Schedules.BootGuard);
        var system = new UninstallDouble { Active = active };
        var tweak = MenuFixture.Tweak("cleanup", "Ajuste sintético");
        var app = fixture.Create([tweak], bootSystem: scheduler, configure: runtime => runtime with { UninstallSystem = system });
        app.Engine.Apply(tweak, dryRun: false);
        BootGuard.Save(fixture.Directory, new BootGuardState(app.Owner, DateTimeOffset.UnixEpoch));

        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, $"8\n2\nS\n{answer}\n0\n");

        LocalizedAssert.Contains("perfil(is) NVIDIA próprios", "NOVAIS boost NVIDIA profile(s)", output);
        LocalizedAssert.Contains("Pronto. Agora é só apagar", "Done. You can now delete", output);
        Assert.Equal(Schedules.BootGuard.Id, Assert.Single(scheduler.Removed));
        Assert.Equal(deletedPlan, system.PlanDeleted);
        Assert.Equal(answer == "S" ? fixture.Directory : null, system.DeleteAfterExit);
        Assert.True(system.NotificationRegistrationCleared);
        Assert.Null(BootGuard.Load(fixture.Directory));
        Assert.Null(app.Snapshots.GetActive());
        Assert.Empty(fixture.Values);
        Assert.True(Directory.Exists(fixture.Directory));
    }

    [Fact]
    public void ErrorReportingKeepsOptInAndRemovesSensitiveDetailsBeforeWritingAFile()
    {
        using var fixture = new MenuFixture();
        var error = new IOException(@"C:\Users\Fixture\secret.txt failed on 192.0.2.9 for fixture@example.test");
        ErrorReporter.Report(error, null);
        ErrorReporter.Report(error, fixture.Directory);
        Assert.Empty(Directory.GetFileSystemEntries(fixture.Directory));

        new AppSettings(ErrorReports: new ErrorReportSettings(Enabled: true)).Save(fixture.Directory);
        ErrorReporter.Report(error, fixture.Directory);
        var output = Assert.Single(Directory.GetFiles(Path.Combine(fixture.Directory, "reports", "errors"), "*.json"));
        using var report = JsonDocument.Parse(File.ReadAllText(output));
        var message = report.RootElement.GetProperty("message").GetString();
        Assert.Contains("<caminho>", message);
        Assert.DoesNotContain("192.0.2.9", message);
        Assert.DoesNotContain("fixture@example.test", message);
    }

    [Fact]
    public void ErrorReportsUseTheirOwnConsentAndTheBetaServerAddress()
    {
        using var fixture = new MenuFixture();
        var installationId = Guid.NewGuid().ToString("D");
        const string server = "https://beta.invalid";
        new AppSettings(Beta: new BetaSettings("PC beta", installationId, Enabled: false, Prompted: true,
                Endpoint: server, Code: "fake-beta-code"),
            ErrorReports: new ErrorReportSettings(Enabled: true, Endpoint: server))
            .Save(fixture.Directory);
        var store = new BetaInstallationTokenStore(Path.Combine(fixture.Directory, "beta-token.dat"), new TestProtector());
        store.Save(new BetaInstallationToken(server, installationId, "fixture-token"));
        using var handler = new CapturingHandler();

        ErrorReporter.Report(new IOException("fixture failure"), fixture.Directory, handler, store);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://beta.invalid/v1/errors", request.Uri!.AbsoluteUri);
        Assert.Equal("Bearer fixture-token", request.Authorization);
        Assert.DoesNotContain("old-endpoint.invalid", request.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void ErrorReportConsentOffMakesNoNetworkCall()
    {
        using var fixture = new MenuFixture();
        new AppSettings(Beta: new BetaSettings("PC beta", Guid.NewGuid().ToString("D"),
                Endpoint: "https://beta.invalid", Code: "fake-beta-code"),
            ErrorReports: new ErrorReportSettings(Enabled: false)).Save(fixture.Directory);
        using var handler = new CapturingHandler();

        ErrorReporter.Report(new IOException("fixture failure"), fixture.Directory, handler);

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void TermsArePersistedOnlyOnInteractiveAcceptance()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        Assert.False(FirstRun.EnsureTermsAccepted(app, redirected: true));
        var rejected = ConsoleReviewTests.Draw(_ => Assert.False(FirstRun.EnsureTermsAccepted(app, redirected: false)), app, "N\n");
        Assert.Contains(Strings.T("terms.declined"), rejected);
        Assert.False(Terms.Accepted(app.Settings));
        var accepted = ConsoleReviewTests.Draw(_ => Assert.True(FirstRun.EnsureTermsAccepted(app, redirected: false)), app, "S\n");
        Assert.Contains(Strings.T("terms.title"), accepted);
        Assert.True(Terms.Accepted(app.Settings));
        Assert.True(FirstRun.EnsureTermsAccepted(app, redirected: true));
    }

    [Fact]
    public void CommunityShowsTheActualPayloadAndRemembersDecliningConsent()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        new AppSettings(Community: new CommunitySettings(Endpoint: "https://example.org"),
            Beta: new BetaSettings(Endpoint: "https://example.org", Code: "fake-beta-code")).Save(fixture.Directory);

        var text = ConsoleReviewTests.Draw(_ => FirstRun.OfferCommunity(app, redirected: false), app, "S\nN\n");

        LocalizedAssert.Contains("exemplo do envio", "sample submission", text);
        Assert.Contains("power-plan", text);
        Assert.True(app.Settings.CommunityOrDefault.Prompted);
        Assert.False(app.Settings.CommunityOrDefault.Enabled);
        Assert.Empty(ConsoleReviewTests.Draw(_ => FirstRun.OfferCommunity(app, redirected: false), app, ""));
    }

    [Fact]
    public void UpdateOfferDeclinesThenShowsVerificationFailureWithoutRewritingTheFixture()
    {
        using var fixture = new MenuFixture();
        var source = Package(fixture);
        source.Trusted = false;
        var app = fixture.Create([], configure: runtime => runtime with { UpdateSystem = source });
        var declined = ConsoleReviewTests.Draw(_ => FirstRun.OfferUpdate(app, redirected: false), app, "N\n");
        Assert.Contains("99.0.0", declined);
        Assert.Empty(source.Downloads);
        var confirmed = ConsoleReviewTests.Draw(_ => FirstRun.OfferUpdate(app, redirected: false), app, "S\n");
        LocalizedAssert.Contains("Atualização não instalada", "Update was not installed", confirmed);
        LocalizedAssert.Contains("assinatura digital", "digital signature", confirmed);
        Assert.Equal("previous fixture", File.ReadAllText(source.CurrentExecutable!));
        Assert.Single(source.Downloads);
    }

    [Fact]
    public void UpdateKeepsTheCurrentExeWhenTheNewOneCannotBePutInPlace()
    {
        using var fixture = new MenuFixture();
        var source = Package(fixture);
        var app = fixture.Create([], configure: runtime => runtime with
        {
            UpdateSystem = source,
            UpdateFileSystem = new UpdateFiles(source.CurrentExecutable!)
        });
        Assert.ThrowsAny<IOException>(() => app.Updater.Install(app.Updater.Check(app.Log)!, app.Log));
        Assert.Equal("previous fixture", File.ReadAllText(source.CurrentExecutable!));
        Assert.Contains(fixture.Messages, message => message.Contains("A versão atual foi mantida", StringComparison.Ordinal));
    }

    [Fact]
    public void UpdateUsesTheManifestAddressFromSettingsAndRollbackSwapsTheExes()
    {
        using var fixture = new MenuFixture();
        var source = Package(fixture);
        var app = fixture.Create([], configure: runtime => runtime with { UpdateSystem = source });
        new AppSettings(Updates: new UpdateSettings(true, "https://dl.example.org/latest.json")).Save(fixture.Directory);
        app = fixture.Create([], configure: runtime => runtime with { UpdateSystem = source });
        app.Updater.Install(app.Updater.Check(app.Log)!, app.Log);
        Assert.Equal("https://dl.example.org/latest.json", source.RequestedManifest);
        Assert.Equal("new fixture", File.ReadAllText(source.CurrentExecutable!));
        Assert.True(app.Updater.Rollback(app.Log));
        Assert.Equal("previous fixture", File.ReadAllText(source.CurrentExecutable!));
        Assert.False(File.Exists(Path.Combine(fixture.Directory, "NOVAIS boost.novo.exe")));
    }

    private static UpdateDouble Package(MenuFixture fixture)
    {
        var current = Path.Combine(fixture.Directory, "NOVAIS boost.exe");
        File.WriteAllText(current, "previous fixture");
        return new UpdateDouble(current);
    }

    private sealed class UpdateDouble(string current) : IUpdateSystem, IDisposable
    {
        private static readonly byte[] NewExe = Encoding.UTF8.GetBytes("new fixture");
        public string? CurrentExecutable { get; set; } = current;
        public string? RawManifest { get; set; }
        public List<string> Downloads { get; } = [];
        public bool Trusted { get; set; } = true;
        public string OfferedPublisher { get; set; } = "Fixture publisher";
        public string FetchManifest(string url) => (RequestedManifest = url) is null ? "" : RawManifest ?? JsonSerializer.Serialize(
            new UpdateManifest("99.0.0", "https://github.com/example/release.exe", Convert.ToHexString(SHA256.HashData(NewExe))), ReportStore.Json);
        public byte[] Download(string url) { Downloads.Add(url); return NewExe; }
        public string? RequestedManifest { get; private set; }
        public void Dispose() { }
        public bool IsTrusted(string file) => Trusted && File.Exists(file);
        public string? Publisher(string file) => file == CurrentExecutable ? "Fixture publisher" : OfferedPublisher;
    }

    private sealed class UpdateFiles(string currentExecutable) : IUpdateFileSystem
    {
        public bool Exists(string path) => File.Exists(path);
        public void WriteAllBytes(string path, byte[] bytes) => File.WriteAllBytes(path, bytes);
        public void Delete(string path) => File.Delete(path);
        public void Move(string source, string destination, bool overwrite = false)
        {
            if (Path.GetFileName(source).Equals("NOVAIS boost.novo.exe", StringComparison.Ordinal) && destination == currentExecutable)
                throw new IOException("Fixture blocks placing the new executable.");
            if (overwrite)
                File.Move(source, destination, overwrite: true);
            else
                File.Move(source, destination);
        }
    }

    private sealed record CapturedRequest(HttpMethod Method, Uri? Uri, string? Authorization, string? Body);

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public List<CapturedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new CapturedRequest(request.Method, request.RequestUri,
                request.Headers.Authorization?.ToString(), body));
            return new HttpResponseMessage(HttpStatusCode.Accepted);
        }
    }

    private sealed class TestProtector : NovaisBoost.App.Telemetry.IUserDataProtector
    {
        public byte[] Protect(ReadOnlySpan<byte> data) => Transform(data);
        public byte[] Unprotect(ReadOnlySpan<byte> data) => Transform(data);

        private static byte[] Transform(ReadOnlySpan<byte> data)
        {
            var protectedData = data.ToArray();
            for (var index = 0; index < protectedData.Length; index++)
                protectedData[index] ^= 0xA5;
            return protectedData;
        }
    }

    private sealed class UninstallDouble : IUninstallSystem
    {
        public bool Active { get; init; }
        public bool PlanDeleted { get; private set; }
        public bool NotificationRegistrationCleared { get; private set; }
        public string? DeleteAfterExit { get; private set; }
        public void RemoveScheduleFolder() => throw new Win32Exception(2);
        public int DeleteOwnProfiles() => 2;
        public bool OwnPlanInstalled() => true;
        public Guid? ActivePlan() => Active ? PowerPlans.Novais : Guid.NewGuid();
        public void DeleteOwnPlan() => PlanDeleted = true;
        public void ClearNotificationRegistration() => NotificationRegistrationCleared = true;
        public void DeleteDataAfterExit(string directory) => DeleteAfterExit = directory;
    }
}
