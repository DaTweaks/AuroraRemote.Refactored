using AuroraRemote.Core.Transport;

namespace AuroraRemote.Core;

public sealed partial class AuroraRadio : IDisposable
{
    private readonly ISerialTransport SerialPort1, SerialPort2;
    private readonly RadioTimer TimerPTT, TimerRadio, TimerRadioAlive;
    private readonly object gate = new();
    private readonly SynchronizationContext? context;
    private readonly Com Com = new();
    private volatile bool disposed;
    private int connection, programConnection;

    public event Action<string,string>? Log;
    public event Action<string>? StatusChanged;
    public event Action<bool>? PttChanged;
    public event Action? DisplayCleared;
    public event Action<DisplayUpdate>? DisplayChanged;
    public string Status { get; private set; } = "START";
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
        SerialPort1 = radio;
        SerialPort2 = program;
        TimerPTT = new(300000, TimerPTToff, Dispatch);
        TimerRadio = new(2000, TimerRadioOff, Dispatch);
        TimerRadioAlive = new(5000, TimerRadioAliveCheck, Dispatch);
        SerialPort1.BytesReceived += OnBytes;
        SerialPort2.PinChanged += OnPin;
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
        Dispatch(() => { if (connection == id && SerialPort1.IsOpen) Receive(data); });
    }

    private void OnPin(bool cts)
    {
        int id = Volatile.Read(ref programConnection);
        Dispatch(() => { if (programConnection == id && SerialPort2.IsOpen) FunctionPttRts(cts, "Program"); });
    }

    public static string[] GetPortNames() => SerialPorts.GetPortNames();
    public void ListDevices()
    {
        if (OperatingSystem.IsWindows()) PortDiscovery.ListDevices(DebugLogTextInsert);
    }

    public void Connect(string portName)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            connection++;
            Com.firstByte = Com.lastByte = false;
            Com.rxPrint = -1;
            SerialPort1.Open(portName, true);
            try
            {
                SerialPort1.RtsEnable = false;
                SerialPort1.DtrEnable = false;
                TimerRadio.Enabled = true;
                KeySend("ComPortON1", [0x00, 0x21, 0x02, 0x85]);
            }
            catch
            {
                TimerRadio.Enabled = false;
                SerialPort1.Close();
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
            SerialPort1.RtsEnable = false;
            SerialPort1.DtrEnable = false;
            SerialPort1.Close();
            RadioStatus(false);
        }
    }

    public void ConnectProgram(string portName)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            programConnection++;
            SerialPort2.Open(portName, false);
        }
    }

    public void DisconnectProgram()
    {
        lock (gate)
        {
            programConnection++;
            SerialPort2.Close();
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
            KeySend($"Button-{button}", command);
        }
    }

    public void Button(AuroraKeys key, bool pressed)
    {
        lock (gate)
        {
            bool power = key == AuroraKeys.Power;
            if (power) TimerRadioAlive.Enabled = !pressed && TimerRadio.Enabled;

            var command = RadioCommands.GetKeyBytes(pressed ? key : AuroraKeys.None);
            KeySend($"Button-{key}", command, power && pressed);
        }
    }

    public void SetPtt(bool pressed)
    {
        lock (gate) FunctionPttRts(pressed, "Button");
    }
    public void Send(string source, byte[] command)
    {
        lock (gate) KeySend(source, command);
    }
    public void SetProgrammingVoltage(int voltage)
    {
        lock (gate)
        {
            SerialPort1.RtsEnable = voltage == 13;
            SerialPort1.DtrEnable = voltage == 12;
        }
    }
    private void DebugLogTextInsert(string source, string message) => Log?.Invoke(source, message);
    private void PowerStatusTextUpdate(string status)
    {
        if (Status == status) return;
        Status = status;
        StatusChanged?.Invoke(status);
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
            SerialPort1.BytesReceived -= OnBytes;
            SerialPort2.PinChanged -= OnPin;
            try { SerialPort1.Dispose(); }
            finally { SerialPort2.Dispose(); }
        }
    }
}
