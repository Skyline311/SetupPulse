namespace SetupPulse.App;

internal sealed partial class MainWindow
{
    readonly System.Windows.Forms.Timer deferredAudioRefresh = new() { Interval = 2000 };
    void CancelDeferredAudio() { deferredAudioRefresh.Stop(); deferredAudio.Cancel(); }
    async Task RetryDeferredAudio()
    {
        if (busy || engine.Pending != null) return;
        if (!deferredAudio.Pending) { deferredAudioRefresh.Stop(); return; }
        try
        {
            if (await Run(() => deferredAudio.Retry(settings))) await SendState();
            if (!deferredAudio.Pending) deferredAudioRefresh.Stop();
        }
        catch (Exception error)
        {
            CancelDeferredAudio();
            System.Diagnostics.Debug.WriteLine("SetupPulse delayed audio: " + error);
        }
    }
}
