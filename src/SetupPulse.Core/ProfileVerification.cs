namespace SetupPulse.Core;

public static class ProfileVerification
{
    // Confirmation belongs to the monitor set and its primary display. Routine edits
    // retain that approval; native mode validation/readback and rollback still run.
    // Only the host's saved profile may supply approval, never an incoming UI/export value.
    public static SetupProfile ForSave(SetupProfile incoming, SetupProfile? saved)
    {
        bool retain = saved != null && saved.Id == incoming.Id
            && saved.Monitors is { Count: > 0 } before && incoming.Monitors is { Count: > 0 } after
            && saved.VerifiedHash == Validation.MonitorHash(before)
            && before.Count == after.Count
            && after.All(target => before.Any(previous =>
                previous.DeviceId.Equals(target.DeviceId, StringComparison.OrdinalIgnoreCase)
                && previous.Primary == target.Primary));
        return incoming with { VerifiedHash = retain ? Validation.MonitorHash(incoming.Monitors!) : null };
    }
}
