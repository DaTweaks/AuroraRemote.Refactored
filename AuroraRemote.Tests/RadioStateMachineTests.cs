using AuroraRemote.Core;

namespace AuroraRemote.Tests;

public class RadioStateMachineTests
{
    [Fact]
    public void TimeoutKeepsPortConnectedAndAValidFrameRestoresIt()
    {
        var state = new RadioStateMachine();
        state.Apply(RadioSignal.Connected);
        Assert.Equal(RadioConnection.AwaitingResponse, state.Connection);
        state.Apply(RadioSignal.PacketReceived);
        state.Apply(RadioSignal.Timeout);
        Assert.Equal(RadioConnection.TimedOut, state.Connection);
        Assert.False(state.CanSend);
        Assert.Equal(RadioState.Off, state.Status);
        state.Apply(RadioSignal.PacketReceived);
        Assert.Equal(RadioConnection.Online, state.Connection);
        Assert.Equal(RadioState.On, state.Status);
    }

    [Fact]
    public void DisconnectClearsPttAndLateEventsDoNotReopenPort()
    {
        var state = new RadioStateMachine();
        state.Apply(RadioSignal.Connected);
        state.Apply(RadioSignal.PttDown);
        state.Apply(RadioSignal.Disconnected);
        state.Apply(RadioSignal.PacketReceived);
        state.Apply(RadioSignal.Timeout);
        Assert.False(state.PttActive);
        Assert.Equal(RadioConnection.Disconnected, state.Connection);
        Assert.Equal(RadioState.Off, state.Status);
    }
}
