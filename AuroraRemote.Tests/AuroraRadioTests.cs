using AuroraRemote.Core;
using AuroraRemote.Core.Transport;

namespace AuroraRemote.Tests;

public class AuroraRadioTests : IDisposable
{
    private sealed class InlineContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state) => d(state);
    }

    private sealed class FakePort : ISerialTransport
    {
        public bool IsOpen { get; private set; }
        public bool RtsEnable { get; set; }
        public bool DtrEnable { get; set; }
        public bool BreakState { get; set; }
        public List<byte[]> Writes { get; } = new();
        public event Action<byte[]>? BytesReceived;
        public event Action<bool>? PinChanged;
        public void Open(string portName, bool readBytes) => IsOpen = true;
        public void Close() => IsOpen = false;
        public void Dispose() => Close();
        public void Write(byte[] data) => Writes.Add(data.ToArray());
        public void Receive(params byte[] data) => BytesReceived?.Invoke(data);
        public void Pin(bool cts) => PinChanged?.Invoke(cts);
    }

    private readonly FakePort port = new(), program = new();
    private readonly AuroraRadio radio;

    public AuroraRadioTests()
    {
        radio = new(port, program, new InlineContext());
        radio.Connect("COM3");
    }

    [Fact]
    public void ConnectSendsInitialCommand()
    {
        Assert.Equal(new byte[] { 0, 0x21, 2, 0x85 }, Assert.Single(port.Writes));
        Assert.False(port.RtsEnable);
        Assert.False(port.DtrEnable);
    }

    [Theory]
    [InlineData(AuroraKeys.Power, 0x08)]
    [InlineData(AuroraKeys.Emergency, 0x10)]
    [InlineData(AuroraKeys.ServiceMode, 0x18)]
    public void KeyPressAndRelease(AuroraKeys key, byte code)
    {
        radio.Button(key, true);
        radio.Button(key, false);
        Assert.Equal(new byte[] { 0x21, 2, code, 0xff }, port.Writes[1]);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0xff }, port.Writes[2]);
    }

    [Fact]
    public void PttButtonAlsoControlsRts()
    {
        radio.Button(AuroraButtons.PTT, true);
        Assert.True(port.RtsEnable);
        radio.Button(AuroraButtons.PTT, false);
        Assert.False(port.RtsEnable);
    }

    [Theory]
    [InlineData(AuroraButtons.LS, 0x84)]
    [InlineData(AuroraButtons.Down, 0x9a)]
    [InlineData(AuroraButtons.One, 0x87)]
    [InlineData(AuroraButtons.Up, 0x99)]
    [InlineData(AuroraButtons.Enter, 0x88)]
    public void ButtonPressAndRelease(AuroraButtons button, byte code)
    {
        radio.Button(button, true);
        radio.Button(button, false);
        Assert.Equal(new byte[] { 0x21, 2, 0, code }, port.Writes[1]);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0 }, port.Writes[2]);
    }

    [Fact]
    public void SplitFrameAndControlPacketInSameRead()
    {
        List<DisplayUpdate> updates = new();
        radio.DisplayChanged += updates.Add;
        port.Receive(0xff, 89, 2, 0x81);
        Assert.Empty(updates);
        port.Receive(0x10, 0xff, 0xe7, 0x83);
        var update = Assert.Single(updates);
        Assert.Equal(new DisplayColumn(89, 0x81, 7), update.Columns[0]);
        Assert.Equal(new DisplayColumn(90, 0x10, 8), update.Columns[1]);
        Assert.Equal(new DisplayIcon(0, 60, true), Assert.Single(update.Icons));
        Assert.Equal("ON", radio.Status);
    }

    [Fact]
    public void ProgramCtsControlsRadioPtt()
    {
        radio.ConnectProgram("COM4");
        program.Pin(true);
        Assert.True(port.RtsEnable);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0x95 }, port.Writes.Last());
        program.Pin(false);
        Assert.False(port.RtsEnable);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0 }, port.Writes.Last());
        Assert.Empty(program.Writes);
    }

    [Fact]
    public void DisconnectStopsWritesAndClearsDisplay()
    {
        bool cleared = false;
        radio.DisplayCleared += () => cleared = true;
        radio.Disconnect();
        radio.Button(AuroraButtons.One, true);
        Assert.Single(port.Writes);
        Assert.True(cleared);
        Assert.Equal("OFF", radio.Status);
    }

    [Fact]
    public async Task WorksWithoutWinFormsOrSynchronizationContext()
    {
        var standalonePort = new FakePort();
        using var standalone = new AuroraRadio(standalonePort, new FakePort());
        var received = new TaskCompletionSource<DisplayUpdate>(TaskCreationOptions.RunContinuationsAsynchronously);
        standalone.DisplayChanged += frame => received.TrySetResult(frame);
        standalone.Connect("COM5");
        standalonePort.Receive(0xff, 3);
        standalonePort.Receive(1, 0x7f);
        var update = await received.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new DisplayColumn(3, 0x7f, 8), Assert.Single(update.Columns));
        Assert.Empty(update.Icons);
    }

    [Fact]
    public async Task TimeoutReleasesPtt()
    {
        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        radio.LogPtt = true;
        radio.Log += (source, message) =>
        {
            if (source == "Timer" && message == "PTT: off") released.TrySetResult();
        };
        radio.PttTimeoutMilliseconds = 50;
        radio.SetPtt(true);
        await released.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(port.RtsEnable);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0 }, port.Writes.Last());
    }

    [Fact]
    public void IncompletePacketIsDiscardedOnReconnect()
    {
        port.Receive(0xff, 1, 2);
        radio.Disconnect();
        radio.Connect("COM3");
        List<DisplayUpdate> updates = new();
        radio.DisplayChanged += updates.Add;
        port.Receive(0xff, 4, 1, 0x22);
        Assert.Equal(new DisplayColumn(4, 0x22, 8), Assert.Single(Assert.Single(updates).Columns));
    }

    public void Dispose() => radio.Dispose();
}
