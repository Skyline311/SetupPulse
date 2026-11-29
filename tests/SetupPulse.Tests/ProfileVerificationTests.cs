using SetupPulse.Core;

namespace SetupPulse.Tests;

public sealed class ProfileVerificationTests
{
    static readonly DisplaySetting Main = new("main", "Main", 1920, 1080, 0, 0, 1, 60, 100, true);
    static readonly DisplaySetting Side = new("side", "Side", 1280, 720, 1920, 0, 1, 60, 100, false);
    static SetupProfile Confirmed => new("pc", "PC", [Main, Side], VerifiedHash: Validation.MonitorHash([Main, Side]));

    [Theory]
    [InlineData("refresh")]
    [InlineData("scale")]
    [InlineData("position")]
    [InlineData("resolution")]
    [InlineData("rotation")]
    [InlineData("display-name")]
    [InlineData("profile-name")]
    [InlineData("audio")]
    [InlineData("shortcut")]
    [InlineData("order")]
    [InlineData("id-case")]
    public void RoutineEditsKeepConfirmationAndHomeAssistantChoice(string change)
    {
        var saved = Confirmed;
        var edited = change switch {
            "refresh" => saved with { Monitors = [Main with { RefreshRate = 144 }, Side] },
            "scale" => saved with { Monitors = [Main with { Scale = 125 }, Side] },
            "position" => saved with { Monitors = [Main, Side with { Y = 100 }] },
            "resolution" => saved with { Monitors = [Main, Side with { Width = 1920, Height = 1080 }] },
            "rotation" => saved with { Monitors = [Main, Side with { Width = 720, Height = 1280, Rotation = 2 }] },
            "display-name" => saved with { Monitors = [Main with { Name = "New name" }, Side] },
            "profile-name" => saved with { Name = "Office" },
            "audio" => saved with { Audio = new(new("headset")) },
            "shortcut" => saved with { Shortcut = "Ctrl+Alt+9" },
            "order" => saved with { Monitors = [Side, Main] },
            "id-case" => saved with { Monitors = [Main with { DeviceId = "MAIN" }, Side with { DeviceId = "SIDE" }] },
            _ => throw new Exception("Unknown edit")
        };
        // The client may clear its field; only the saved host profile establishes trust.
        var result = ProfileVerification.ForSave(edited with { VerifiedHash = null }, saved);
        Validation.Settings(Settings.Empty with { Profiles = [result] });
        Assert.Equal(Validation.MonitorHash(result.Monitors!), result.VerifiedHash);
        Assert.True(HomeAssistantProtocol.CanActivate(result));
        Assert.Equal("pc", HomeAssistantProtocol.Choices(Settings.Empty with { Profiles = [result] }).Single().Id);
        Assert.Equal(60, saved.Monitors![0].RefreshRate);
    }
    [Theory]
    [InlineData("added")]
    [InlineData("removed")]
    [InlineData("replaced")]
    [InlineData("primary")]
    public void ChangedParticipatingMonitorsOrPrimaryRequireConfirmation(string change)
    {
        var saved = Confirmed;
        var edited = saved with { Monitors = change switch {
            "added" => [Main, Side, Side with { DeviceId = "third", X = 3200 }],
            "removed" => [Main],
            "replaced" => [Main, Side with { DeviceId = "replacement" }],
            "primary" => [Main with { Primary = false, X = -1920 }, Side with { Primary = true, X = 0 }],
            _ => throw new Exception("Unknown edit")
        } };
        var result = ProfileVerification.ForSave(edited, saved);
        Validation.Settings(Settings.Empty with { Profiles = [result] });
        Assert.Null(result.VerifiedHash); Assert.False(HomeAssistantProtocol.CanActivate(result));
    }
    [Theory] [InlineData(null)] [InlineData("stale-or-forged")]
    public void UnconfirmedSavedProfileCannotAcquireApprovalThroughAnEdit(string? hash)
    {
        var saved = Confirmed with { VerifiedHash = hash };
        var edited = saved with { Monitors = [Main with { RefreshRate = 144 }, Side] };
        edited = edited with { VerifiedHash = Validation.MonitorHash(edited.Monitors!) };
        Assert.Null(ProfileVerification.ForSave(edited, saved).VerifiedHash);
    }
    [Fact] public void NewDuplicateAndImportedProfilesCannotBorrowIncomingOrAnotherProfilesApproval()
    {
        var profile = Confirmed;
        Assert.Null(ProfileVerification.ForSave(profile, null).VerifiedHash);
        Assert.Null(ProfileVerification.ForSave(profile with { Id = "copy" }, profile).VerifiedHash);
        Assert.Null(ProfileVerification.ForSave(profile, profile with { Monitors = null }).VerifiedHash);
    }
    [Fact] public void RemovingMonitorSettingsDoesNotCarryStaleMonitorApproval()
    {
        var result = ProfileVerification.ForSave(Confirmed with { Monitors = null, Audio = new(new("headset")) }, Confirmed);
        Assert.Null(result.VerifiedHash); Assert.True(HomeAssistantProtocol.CanActivate(result));
    }
    [Fact] public void ApprovalSurvivesRepeatedEditsAndJsonRoundTrip()
    {
        var saved = Json.Decode<SetupProfile>(Json.Encode(Confirmed));
        saved = ProfileVerification.ForSave(saved with { Monitors = [Main with { RefreshRate = 144 }, Side] }, saved);
        var next = ProfileVerification.ForSave(saved with { Monitors = [saved.Monitors![0] with { Scale = 125 }, Side] }, saved);
        var loaded = Json.Decode<SetupProfile>(Json.Encode(next));
        Assert.True(HomeAssistantProtocol.CanActivate(loaded)); Assert.Equal(144, loaded.Monitors![0].RefreshRate);
        Assert.Equal(125, loaded.Monitors[0].Scale);
    }
}
