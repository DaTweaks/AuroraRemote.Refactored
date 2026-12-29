using AuroraRemote.Core.Transport;

namespace AuroraRemote.Core;

public sealed partial class AuroraRadio : IDisposable
{
    private readonly ISerialTransport radioPort, pttPort;
    private readonly RadioTimer TimerPTT, TimerRadio, TimerRadioAlive;
    private readonly object gate = new();
    private readonly SynchronizationContext? context;
    private readonly PacketParser parser = new();
    private readonly RadioStateMachine state = new();
    private volatile bool disposed;
    private int connection, programConnection;

    public event Action<RadioLogEntry>? Log;
    public event Action<RadioState>? StatusChanged;
    public event Action<bool>? PttChanged;
    public event Action<DisplayUpdate>? DisplayChanged;
    public RadioState Status => state.Status;
    public RadioConnection Connection => state.Connection;
    public bool IsTransmitting => state.PttActive;
    public bool LogCommands { get; set; }
    public bool LogPtt { get; set; }
    public bool LogReceived { get; set; }
    public bool DumpPackets { get; set; }
    public int PttTimeoutMilliseconds
    {
        get => TimerPTT.Interval;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            TimerPTT.Interval = value;
        }
    }

    public AuroraRadio(SynchronizationContext? context = null)
        : this(new SerialPorts(), new SerialPorts(), context) { }

    internal AuroraRadio(ISerialTransport radio, ISerialTransport program, SynchronizationContext? context = null,
        int timeoutMilliseconds = 2000, int keepAliveMilliseconds = 5000)
    {
        this.context = context;
        radioPort = radio;
        pttPort = program;
        TimerPTT = new(300000, () => SetPtt(false, CommandSource.Timer), Dispatch);
        TimerRadio = new(timeoutMilliseconds, () => Transition(RadioSignal.Timeout), Dispatch);
        TimerRadioAlive = new(keepAliveMilliseconds, SendKeepAlive, Dispatch);
        parser.PacketReceived += OnPacket;
        parser.UnframedReceived += OnUnframed;
        parser.InvalidHeader += header => { if (DumpPackets) Dump(header); };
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
                if (disposed) return;
                try { action(); }
                catch (Exception ex) when (ex is IOException or TimeoutException)
                {
                    WriteLog(CommandSource.Radio, ex.Message, LogLevel.Error);
                }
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
        int session = Volatile.Read(ref connection);
        Dispatch(() =>
        {
            if (programConnection == id && connection == session && pttPort.IsOpen)
                SetPtt(cts, CommandSource.ExternalProgram);
        });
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
            if (radioPort.IsOpen) throw new InvalidOperationException("Radio port is already open.");
            connection++;
            parser.Reset();
            lastControlStatus = 0;
            powerHeld = false;
            radioPort.Open(portName, PortType.Radio);
            try
            {
                radioPort.RtsEnable = false;
                radioPort.DtrEnable = false;
                Transition(RadioSignal.Connected);
                KeySend(CommandSource.Connect, [0x00, 0x21, 0x02, 0x85]);
            }
            catch
            {
                radioPort.Close();
                Transition(RadioSignal.Disconnected);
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
            parser.Reset();
            bool wasTransmitting = state.PttActive;
            try
            {
                CancelPowerPulse();
                if (radioPort.IsOpen)
                {
                    radioPort.RtsEnable = false;
                    radioPort.DtrEnable = false;
                }
            }
            finally
            {
                radioPort.Close();
                Transition(RadioSignal.Disconnected);
                if (wasTransmitting) PttChanged?.Invoke(false);
            }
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
            try
            {
                CancelPowerPulse();
                if (radioPort.IsOpen) radioPort.RtsEnable = false;
            }
            finally
            {
                state.Apply(RadioSignal.Disconnected);
                try { radioPort.Dispose(); }
                finally { pttPort.Dispose(); }
            }
        }
    }
}
