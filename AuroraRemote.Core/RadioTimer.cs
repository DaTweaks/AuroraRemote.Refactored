namespace AuroraRemote.Core;

// Queue timer ticks on the same context as received frames. Ignore superseded ticks.
internal sealed class RadioTimer(int milliseconds, Action tick, Action<Action> dispatch) : IDisposable
{
    private Timer? timer;
    private int generation;
    public int Interval { get; set; } = milliseconds;
    public bool Enabled
    {
        get => timer != null;
        set
        {
            if (Enabled == value) return;
            int id = ++generation;
            timer?.Dispose();
            timer = value ? new Timer(_ => dispatch(() =>
            {
                if (id == generation) tick();
            }), null, Interval, Interval) : null;
        }
    }
    public void Dispose() => Enabled = false;
}
