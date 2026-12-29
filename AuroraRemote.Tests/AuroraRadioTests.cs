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
        public void Open(string portName, PortType type) => IsOpen = true;
        public void Close() => IsOpen = false;
        public void Dispose() => Close();
        public bool FailWrites { get; set; }
        public void Write(byte[] data)
        {
            if (FailWrites) throw new IOException("Simulated port failure");
            Writes.Add(data.ToArray());
        }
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
        Assert.Equal(89, update.StartAddress);
        Assert.Equal(new byte[] { 0x81, 0x10 }, update.Data.ToArray());
        Assert.Equal(RadioState.On, radio.Status);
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
    public void DisconnectStopsWritesAndReportsOff()
    {
        List<RadioState> states = new();
        radio.StatusChanged += states.Add;
        radio.Disconnect();
        radio.Button(AuroraButtons.One, true);
        Assert.Single(port.Writes);
        Assert.Equal(RadioState.Off, Assert.Single(states));
        Assert.Equal(RadioState.Off, radio.Status);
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
        Assert.Equal(3, update.StartAddress);
        Assert.Equal(0x7f, Assert.Single(update.Data.ToArray()));
    }

    [Fact]
    public async Task TimeoutReleasesPtt()
    {
        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        radio.LogPtt = true;
        radio.Log += entry =>
        {
            if (entry.Source == CommandSource.Timer && entry.Level == LogLevel.Information) released.TrySetResult();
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
        var update = Assert.Single(updates);
        Assert.Equal(4, update.StartAddress);
        Assert.Equal(0x22, Assert.Single(update.Data.ToArray()));
    }

    [Fact]
    public void StateChangesAreTypedAndOnlyRaisedOnce()
    {
        Assert.Equal(RadioState.Start, radio.Status);
        List<RadioState> states = new();
        radio.StatusChanged += states.Add;
        port.Receive(0xff, 0xe7, 0x83);
        port.Receive(0xff, 0xe7, 0x83);
        radio.Disconnect();
        Assert.Equal(new[] { RadioState.On, RadioState.Off }, states);
    }

    [Fact]
    public void CommandLogsIdentifyButtonAndKey()
    {
        List<RadioLogEntry> entries = new();
        radio.LogCommands = true;
        radio.Log += entries.Add;
        radio.Button(AuroraButtons.One, true);
        radio.Button(AuroraKeys.ServiceMode, true);
        Assert.Equal(AuroraButtons.One, entries[0].Button);
        Assert.Equal(AuroraKeys.ServiceMode, entries[1].Key);
        Assert.All(entries, entry => Assert.Equal(LogLevel.Debug, entry.Level));
    }

    [Fact]
    public void ExternalPttReportsItsSource()
    {
        radio.LogPtt = true;
        List<RadioLogEntry> entries = new();
        radio.Log += entries.Add;
        radio.ConnectProgram("COM4");
        program.Pin(true);
        Assert.Equal(CommandSource.ExternalProgram, Assert.Single(entries).Source);
        Assert.Equal(RadioState.Transmitting, radio.Status);
        port.Receive(0xff, 0xe7, 0x83);
        Assert.Equal(RadioState.Ptt, radio.Status);
    }

    [Fact]
    public void DisconnectedPttReportsError()
    {
        radio.Disconnect();
        List<RadioLogEntry> entries = new();
        radio.Log += entries.Add;
        radio.SetPtt(true);
        Assert.Equal(RadioState.Error, radio.Status);
        Assert.Equal(LogLevel.Error, Assert.Single(entries).Level);
    }

    [Fact]
    public void InvalidHeaderDoesNotMarkRadioOnline()
    {
        port.Receive(0xff, 1, 17);
        Assert.Equal(RadioConnection.AwaitingResponse, radio.Connection);
        port.Receive(0xff, 0xe7, 0x81);
        Assert.Equal(RadioConnection.Online, radio.Connection);
    }

    [Fact]
    public void ConvenienceCommandsPreserveWireFormat()
    {
        radio.Press(AuroraButtons.One);
        radio.Release(AuroraButtons.One);
        radio.StartTransmission();
        radio.StopTransmission();
        Assert.Equal(new byte[] { 0x21, 2, 0, 0x87 }, port.Writes[1]);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0 }, port.Writes[2]);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0x95 }, port.Writes[3]);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0 }, port.Writes[4]);
        Assert.Equal(RadioState.On, radio.Status);
    }

    private static async Task WaitForTimeout(AuroraRadio target)
    {
        var timeout = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        target.StatusChanged += state => { if (state == RadioState.Off) timeout.TrySetResult(); };
        target.Connect("COM5");
        await timeout.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task PowerPulseIsAsyncAndReleaseIsSentAfterBreak()
    {
        var transport = new FakePort();
        using var target = new AuroraRadio(transport, new FakePort(), new InlineContext(), 100);
        await WaitForTimeout(target);
        var press = target.ButtonAsync(AuroraKeys.Power, true);
        Assert.True(transport.BreakState);
        Assert.False(press.IsCompleted);
        var release = target.ButtonAsync(AuroraKeys.Power, false);
        Assert.Single(transport.Writes);
        await Task.WhenAll(press, release).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(transport.BreakState);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0xff }, transport.Writes.Last());
    }

    [Fact]
    public async Task ReconnectCancelsBreakAndDropsPendingRelease()
    {
        var transport = new FakePort();
        using var target = new AuroraRadio(transport, new FakePort(), new InlineContext(), 50);
        await WaitForTimeout(target);
        var press = target.PowerOnAsync();
        target.Release(AuroraKeys.Power);
        target.Disconnect();
        target.Connect("COM6");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => press);
        Assert.False(transport.BreakState);
        Assert.Equal(2, transport.Writes.Count);
    }

    [Fact]
    public async Task PttReleaseIsSentEvenWhenRadioStopsResponding()
    {
        var transport = new FakePort();
        using var target = new AuroraRadio(transport, new FakePort(), new InlineContext(), 50);
        var timedOut = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        target.StatusChanged += state => { if (state == RadioState.Ptt) timedOut.TrySetResult(); };
        target.Connect("COM5");
        target.StartTransmission();
        await timedOut.Task.WaitAsync(TimeSpan.FromSeconds(5));
        target.StopTransmission();
        Assert.False(transport.RtsEnable);
        Assert.Equal(new byte[] { 0x21, 2, 0, 0 }, transport.Writes.Last());
        Assert.Equal(RadioState.Off, target.Status);
    }

    [Fact]
    public void FailedPttWriteReleasesRts()
    {
        port.FailWrites = true;
        Assert.Throws<IOException>(() => radio.StartTransmission());
        Assert.False(port.RtsEnable);
        Assert.False(radio.IsTransmitting);
        Assert.Equal(RadioState.Error, radio.Status);
    }

    [Fact]
    public async Task TimeoutDiscardsIncompleteFrame()
    {
        var transport = new FakePort();
        using var target = new AuroraRadio(transport, new FakePort(), new InlineContext(), 100);
        var timeout = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        target.StatusChanged += state => { if (state == RadioState.Off) timeout.TrySetResult(); };
        List<DisplayUpdate> updates = [];
        target.DisplayChanged += updates.Add;
        target.Connect("COM5");
        transport.Receive(0xff, 5, 16, 0x11);
        await timeout.Task.WaitAsync(TimeSpan.FromSeconds(5));
        transport.Receive(0xff, 2, 1, 0x80);
        Assert.Equal(2, Assert.Single(updates).StartAddress);
    }

    [Fact]
    public async Task CallerCanCancelPowerWithoutDisconnecting()
    {
        var transport = new FakePort();
        using var target = new AuroraRadio(transport, new FakePort(), new InlineContext(), 50);
        await WaitForTimeout(target);
        using var cancel = new CancellationTokenSource();
        var pulse = target.PowerOnAsync(cancel.Token);
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pulse);
        Assert.False(transport.BreakState);
        Assert.True(transport.IsOpen);
        Assert.Single(transport.Writes);
    }

    [Fact]
    public async Task KeepAliveEchoesMostRecentControlByte()
    {
        var transport = new FakePort();
        using var target = new AuroraRadio(transport, new FakePort(), new InlineContext(), 2000, 50);
        var sent = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        target.LogCommands = true;
        target.Log += entry =>
        {
            if (entry.Source == CommandSource.KeepAlive) sent.TrySetResult(transport.Writes.Last());
        };
        target.Connect("COM5");
        transport.Receive(0xff, 0xe7, 0x99, 0xff, 0xe7, 0x81);
        var command = await sent.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new byte[] { 0x21, 2, 0x83, 0x81 }, command);
    }

    public void Dispose() => radio.Dispose();
}
