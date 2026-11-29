using SetupPulse.Core;

namespace SetupPulse.Tests;

public sealed class DeferredProfileAudioTests : IDisposable
{
    readonly string folder = Path.Combine(Path.GetTempPath(), "SetupPulseTests", Guid.NewGuid().ToString("N"));
    readonly Clock clock = new();
    readonly Hardware hardware = new();
    static readonly DisplaySetting Screen = new("tv", "TV", 3840, 2160, 0, 0, 1, 60, 200, true);
    static readonly SetupProfile Profile = new("tv", "TV", [Screen], Audio: new(new("hdmi")));
    static Settings Settings => Settings.Empty with { Profiles = [Profile] };
    Store Store => new(folder);
    readonly Transaction transaction = new("switch", "confirmed", DateTimeOffset.UtcNow, null, [], "tv", null, Warning: "HDMI initializing");
    sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    sealed class Hardware : IHardware
    {
        public List<AudioDevice> Audio = [new("speakers", "PC", false, true, true, false, 50, false, true)];
        public List<DisplayDevice> Displays = [new("tv", "TV", true, true, Screen)];
        public int AudioWrites, Restores, DisplayReads;
        public Exception? Error;
        public Inventory Inventory() { DisplayReads++; return new(Displays, Audio); }
        public List<AudioDevice> AudioInventory() => Audio.ToList();
        public void ApplyAudio(AudioFavorite favorite)
        {
            AudioWrites++;
            if (Error != null) throw Error;
            Audio = Audio.Select(a => a.Input ? a : a with { Default = a.Id == favorite.Output!.DeviceId, ConsoleDefault = a.Id == favorite.Output.DeviceId }).ToList();
        }
        public void RestoreAudio(List<AudioDevice> devices) { Restores++; Audio = devices; }
        public void ValidateDisplays(List<DisplaySetting> displays) => throw new Exception("Unexpected display validation");
        public void ApplyDisplays(List<DisplaySetting> displays) => throw new Exception("Unexpected display write");
        public void VerifyDisplays(List<DisplaySetting> displays) => throw new Exception("Unexpected display reconfiguration");
    }
    DeferredProfileAudio Schedule(Transaction? journal = null, SetupProfile? profile = null)
    {
        Store.Write("transaction.json", journal ?? transaction);
        Store.Write("last-good.json", transaction);
        var retry = new DeferredProfileAudio(hardware, Store, clock);
        retry.Schedule(profile ?? Profile, ProfileAudioSelection.Resolve(profile ?? Profile, Settings)!, journal ?? transaction);
        return retry;
    }
    void Ready() => hardware.Audio.Add(new("hdmi", "TV", false, true, false, false, 60, false));
    [Fact] public void LateHdmiAfterInitialWindowIsAppliedWithoutAnyDisplayWrites()
    {
        var retry = Schedule();
        Assert.False(retry.Retry(Settings)); Assert.True(retry.Pending); Assert.Equal(0, hardware.AudioWrites);
        clock.Now += TimeSpan.FromSeconds(45); Ready();
        Assert.True(retry.Retry(Settings)); Assert.False(retry.Pending);
        Assert.True(hardware.Audio.Single(a => a.Id == "hdmi").Default);
        Assert.Null(Store.Read<Transaction>("transaction.json")!.Warning);
        Assert.Null(Store.Read<Transaction>("last-good.json")!.Warning);
        Assert.True(Store.Read<Transaction>("last-good.json")!.Audio.Single(a => a.Id == "hdmi").Default);
        Assert.False(retry.Retry(Settings)); Assert.Equal(1, hardware.AudioWrites);
    }
    [Fact] public void NewInstanceNeverReplaysPreviousFailedAudioAtStartup()
    {
        Schedule(); Ready();
        var retry = new DeferredProfileAudio(hardware, Store, clock);
        Assert.False(retry.Pending); Assert.False(retry.Retry(Settings)); Assert.Equal(0, hardware.AudioWrites);
    }
    [Fact] public void ConfirmationMustFinishBeforeAudioIsRetried()
    {
        var retry = Schedule(transaction with { Phase = "pending" }); Ready();
        Assert.False(retry.Retry(Settings)); Assert.True(retry.Pending); Assert.Equal(0, hardware.AudioWrites);
        Store.Write("transaction.json", transaction);
        Assert.True(retry.Retry(Settings));
    }
    [Fact] public void MissingDeviceExpiresWithoutBackgroundWritesOrInfinitePolling()
    {
        var retry = Schedule(); clock.Now += TimeSpan.FromMinutes(2); Ready();
        Assert.False(retry.Retry(Settings)); Assert.False(retry.Pending); Assert.Equal(0, hardware.AudioWrites);
    }
    [Theory] [InlineData("rolledBack")] [InlineData("failed")] [InlineData("new-transaction")]
    public void RollbackFailureOrAnotherSwitchCancelsRetry(string phase)
    {
        var retry = Schedule(); Ready();
        Store.Write("transaction.json", phase == "new-transaction" ? transaction with { Id = "other" } : transaction with { Phase = phase });
        Assert.False(retry.Retry(Settings)); Assert.False(retry.Pending); Assert.Equal(0, hardware.AudioWrites);
    }
    [Fact] public void ExplicitUserAudioSelectionCanCancelEvenWhenFallbackRemainsIdentical()
    {
        var retry = Schedule(); retry.Cancel(); Ready();
        Assert.False(retry.Retry(Settings)); Assert.Equal(0, hardware.AudioWrites);
    }
    [Theory] [InlineData("audio")] [InlineData("layout")] [InlineData("removed")]
    public void EditedOrRemovedProfileCancelsRetry(string kind)
    {
        var retry = Schedule(); Ready();
        var changed = kind == "audio" ? Profile with { Audio = new(new("headset")) } : Profile with { Monitors = [Screen with { Scale = 100 }] };
        Assert.False(retry.Retry(Settings with { Profiles = kind == "removed" ? [] : [changed] }));
        Assert.False(retry.Pending); Assert.Equal(0, hardware.AudioWrites);
    }
    [Fact] public void ExternalMonitorLayoutChangeCancelsRetry()
    {
        var retry = Schedule(); Ready(); hardware.Displays = [];
        Assert.False(retry.Retry(Settings)); Assert.False(retry.Pending); Assert.Equal(0, hardware.AudioWrites);
    }
    [Theory] [InlineData(false)] [InlineData(true)]
    public void ExternalDefaultAudioChangeIsPreserved(bool consoleOnly)
    {
        var retry = Schedule(); Ready();
        hardware.Audio[0] = hardware.Audio[0] with { Default = consoleOnly, ConsoleDefault = false };
        hardware.Audio.Add(new("headset", "Headset", false, true, !consoleOnly, false, 20, false, true));
        Assert.False(retry.Retry(Settings)); Assert.False(retry.Pending); Assert.Equal(0, hardware.AudioWrites);
    }
    [Fact] public void WindowsAlreadySelectingTargetHdmiDoesNotCancelContinuation()
    {
        var retry = Schedule(); Ready();
        hardware.Audio = hardware.Audio.Select(a => a with { Default = a.Id == "hdmi", ConsoleDefault = a.Id == "hdmi" }).ToList();
        Assert.True(retry.Retry(Settings)); Assert.Null(Store.Read<Transaction>("transaction.json")!.Warning);
    }
    [Fact] public void EndpointDisappearingDuringApplyRemainsBoundedAndRetryable()
    {
        var retry = Schedule(); Ready(); hardware.Error = new DeviceUnavailableException("Disconnected again");
        Assert.False(retry.Retry(Settings)); Assert.True(retry.Pending);
        hardware.Error = null; Assert.True(retry.Retry(Settings)); Assert.Equal(0, hardware.Restores);
    }
    [Fact] public void OtherAudioFailureRestoresOnlyAudioAndReportsWarningWithoutUndoingDisplays()
    {
        var retry = Schedule(); Ready(); hardware.Error = new InvalidOperationException("Policy failure");
        Assert.True(retry.Retry(Settings)); Assert.False(retry.Pending); Assert.Equal(1, hardware.Restores);
        var journal = Store.Read<Transaction>("transaction.json")!;
        Assert.Equal("confirmed", journal.Phase); Assert.Contains("Policy failure", journal.Warning);
        Assert.False(retry.Retry(Settings)); Assert.Equal(1, hardware.AudioWrites);
    }
    public void Dispose() { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
}
