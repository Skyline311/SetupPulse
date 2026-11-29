namespace SetupPulse.Core;

// A short-lived continuation of an explicit setup switch, never a startup/wake policy.
// The host calls Retry under the same transaction mutex as ordinary switches.
public sealed class DeferredProfileAudio(IHardware hardware, Store store, TimeProvider? clock = null)
{
    readonly TimeProvider time = clock ?? TimeProvider.System;
    sealed record Request(SetupProfile Profile, AudioFavorite Favorite, string TransactionId, DateTimeOffset Expires, List<AudioDevice> Baseline);
    Request? pending;
    public bool Pending => pending != null;
    public void Cancel() => pending = null;
    public void Schedule(SetupProfile profile, AudioFavorite favorite, Transaction transaction)
    {
        Cancel();
        if (profile.Monitors == null || transaction.ProfileId != profile.Id || transaction.Warning == null || transaction.Applying || transaction.Phase is not ("pending" or "confirmed")) return;
        pending = new(profile, favorite, transaction.Id, time.GetUtcNow().AddMinutes(2), hardware.AudioInventory());
    }
    public bool Retry(Settings settings)
    {
        if (pending is not { } request) return false;
        var transaction = store.Read<Transaction>("transaction.json");
        var profile = settings.Profiles.FirstOrDefault(p => p.Id == request.Profile.Id);
        if (time.GetUtcNow() >= request.Expires || transaction?.Id != request.TransactionId
            || transaction.Phase is not ("pending" or "confirmed") || profile?.Monitors == null
            || Validation.MonitorHash(profile.Monitors) != Validation.MonitorHash(request.Profile.Monitors!)
            || ProfileAudioSelection.Resolve(profile, settings) != request.Favorite)
        { Cancel(); return false; }
        if (transaction.Phase == "pending" || transaction.Applying) return false;
        var inventory = hardware.Inventory();
        if (!ProfileMatching.Matches(profile, settings, inventory) || DefaultsChanged(request, inventory.Audio))
        { Cancel(); return false; }
        if (!AudioMatching.Available(request.Favorite, inventory.Audio)) return false;
        try { hardware.ApplyAudio(request.Favorite); }
        catch (DeviceUnavailableException) { return false; }
        catch (Exception error)
        {
            // Audio errors never roll back an already confirmed monitor arrangement.
            Cancel();
            string message = error.Message;
            try { hardware.RestoreAudio(inventory.Audio); }
            catch (Exception restore) { message += " Wiederherstellung: " + restore.Message; }
            store.Write("transaction.json", transaction with { Warning = "Audio konnte nicht nachgeholt werden: " + message });
            return true;
        }
        Cancel();
        store.Write("transaction.json", transaction with { Warning = null });
        if (store.Read<Transaction>("last-good.json") is { } good && good.Id == transaction.Id)
            store.Write("last-good.json", good with { Audio = hardware.AudioInventory(), Warning = null });
        return true;
    }
    static bool DefaultsChanged(Request request, List<AudioDevice> actual)
    {
        // Windows may choose the requested HDMI output itself as it becomes ready.
        // Preserve any other intervening default-device choice, including external ones.
        bool Changed(string? target, bool input, Func<AudioDevice, bool> role)
        {
            if (target == null) return false;
            string? Before() => request.Baseline.FirstOrDefault(d => d.Input == input && role(d))?.Id;
            string? current = actual.FirstOrDefault(d => d.Input == input && role(d))?.Id;
            return !string.Equals(current, target, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(current, Before(), StringComparison.OrdinalIgnoreCase);
        }
        var f = request.Favorite;
        return Changed(f.Output?.DeviceId, false, d => d.Default) || Changed(f.Output?.DeviceId, false, d => d.ConsoleDefault)
            || Changed(f.Input?.DeviceId, true, d => d.Default) || Changed(f.Input?.DeviceId, true, d => d.ConsoleDefault)
            || Changed(f.CommunicationsOutput, false, d => d.Communications) || Changed(f.CommunicationsInput, true, d => d.Communications);
    }
}
