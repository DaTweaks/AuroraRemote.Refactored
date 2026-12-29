using AuroraRemote.Core.Transport;

namespace AuroraRemote.Core;

public sealed partial class AuroraRadio : IDisposable
{
    private readonly ISerialTransport radioPort, pttPort;
    private readonly RadioTimer TimerPTT, TimerRadio, TimerRadioAlive;
    private readonly object gate = new();
    private readonly SynchronizationContext? context;
    private readonly Com Com = new();
    private volatile bool disposed;
    private int connection, programConnection;

    public event Action<RadioLogEntry>? Log;
    public event Action<RadioState>? StatusChanged;
    public event Action<bool>? PttChanged;
    public event Action<DisplayUpdate>? DisplayChanged;
    public RadioState Status { get; private set; } = RadioState.Start;
    public bool LogCommands { get; set; }
    public bool LogPtt { get; set; }
    public bool LogReceived { get; set; }
    public bool DumpPackets { get; set; }
    public int PttTimeoutMilliseconds
    {
        get => TimerPTT.Interval;
        set => TimerPTT.Interval = value;
    }

    public AuroraRadio(SynchronizationContext? context = null)
        : this(new SerialPorts(), new SerialPorts(), context) { }

    internal AuroraRadio(ISerialTransport radio, ISerialTransport program, SynchronizationContext? context = null)
    {
        this.context = context;
        radioPort = radio;
        pttPort = program;
        TimerPTT = new(300000, TimerPTToff, Dispatch);
        TimerRadio = new(2000, TimerRadioOff, Dispatch);
        TimerRadioAlive = new(5000, TimerRadioAliveCheck, Dispatch);
        radioPort.BytesReceived += OnBytes;
        pttPort.PinChanged += OnPin;
    }

    // Serial callbacks must return before Close can finish. Preserve their order
    // even for a console client without a synchronization context.
    private readonly ConcurrentExclusiveSchedulerPair scheduler = new();
    private void Dispatch(Action action)
    {
        if (disposed) return;
        void Run()
        {
            lock (gate)
            {
                if (!disposed) action();
            }
        }
        if (context != null) context.Post(_ => Run(), null);
        else Task.Factory.StartNew(Run, CancellationToken.None, TaskCreationOptions.None, scheduler.ExclusiveScheduler);
    }

    private void OnBytes(byte[] data)
    {
        int id = Volatile.Read(ref connection);
        Dispatch(() => { if (connection == id && radioPort.IsOpen) Receive(data); });
    }

    private void OnPin(bool cts)
    {
        int id = Volatile.Read(ref programConnection);
        Dispatch(() => { if (programConnection == id && pttPort.IsOpen) SetPtt(cts, CommandSource.ExternalProgram); });
    }

    public static string[] GetPortNames() => SerialPorts.GetPortNames();
    public void ListDevices()
    {
        if (OperatingSystem.IsWindows()) PortDiscovery.ListDevices((source, message) => WriteLog(source, message));
    }

    public void Connect(string portName)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            connection++;
            Com.firstByte = Com.lastByte = false;
            Com.rxPrint = -1;
            radioPort.Open(portName, PortType.Radio);
            try
            {
                radioPort.RtsEnable = false;
                radioPort.DtrEnable = false;
                TimerRadio.Enabled = true;
                KeySend(CommandSource.Connect, [0x00, 0x21, 0x02, 0x85]);
            }
            catch
            {
                TimerRadio.Enabled = false;
                radioPort.Close();
                throw;
            }
        }
    }

    public void Disconnect()
    {
        lock (gate)
        {
            connection++;
            TimerPTT.Enabled = false;
            radioPort.RtsEnable = false;
            radioPort.DtrEnable = false;
            radioPort.Close();
            RadioStatus(false);
        }
    }

    public void ConnectProgram(string portName)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            programConnection++;
            pttPort.Open(portName, PortType.Ptt);
        }
    }

    public void DisconnectProgram()
    {
        lock (gate)
        {
            programConnection++;
            pttPort.Close();
        }
    }

    public void Button(AuroraButtons button, bool pressed)
    {
        if (button == AuroraButtons.PTT)
        {
            SetPtt(pressed);
            return;
        }

        lock (gate)
        {
            var command = RadioCommands.GetButtonBytes(pressed ? button : AuroraButtons.None);
            KeySend(CommandSource.User, command, button: button);
        }
    }

    public void Button(AuroraKeys key, bool pressed)
    {
        lock (gate)
        {
            bool power = key == AuroraKeys.Power;
            if (power) TimerRadioAlive.Enabled = !pressed && TimerRadio.Enabled;

            var command = RadioCommands.GetKeyBytes(pressed ? key : AuroraKeys.None);
            KeySend(CommandSource.User, command, power && pressed, key: key);
        }
    }

    public void SetPtt(bool pressed)
    {
        lock (gate) SetPtt(pressed, CommandSource.User);
    }
    public void Send(CommandSource source, byte[] command)
    {
        lock (gate) KeySend(source, command);
    }
    public void SetProgrammingVoltage(int voltage)
    {
        lock (gate)
        {
            radioPort.RtsEnable = voltage == 13;
            radioPort.DtrEnable = voltage == 12;
        }
    }
    private void WriteLog(CommandSource source, string message, LogLevel level = LogLevel.Information,
        AuroraButtons? button = null, AuroraKeys? key = null)
        => Log?.Invoke(new RadioLogEntry(source, level, message, button, key));

    private void UpdateState(RadioState state)
    {
        if (Status == state) return;
        Status = state;
        StatusChanged?.Invoke(state);
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            TimerPTT.Dispose();
            TimerRadio.Dispose();
            TimerRadioAlive.Dispose();
            radioPort.BytesReceived -= OnBytes;
            pttPort.PinChanged -= OnPin;
            try { radioPort.Dispose(); }
            finally { pttPort.Dispose(); }
        }
    }
}
