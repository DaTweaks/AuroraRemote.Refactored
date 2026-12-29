namespace AuroraRemote.Core;

internal sealed class RadioStateMachine
{
    public RadioConnection Connection { get; private set; }
    public RadioState Status { get; private set; } = RadioState.Start;
    public bool PttActive { get; private set; }
    public bool CanSend => Connection is RadioConnection.AwaitingResponse or RadioConnection.Online;

    public void Apply(RadioSignal signal)
    {
        switch (signal)
        {
            case RadioSignal.Connected:
                Connection = RadioConnection.AwaitingResponse;
                PttActive = false;
                Status = RadioState.Start;
                break;
            case RadioSignal.Disconnected:
                Connection = RadioConnection.Disconnected;
                PttActive = false;
                Status = RadioState.Off;
                break;
            case RadioSignal.PacketReceived when Connection != RadioConnection.Disconnected:
                Connection = RadioConnection.Online;
                Status = PttActive ? RadioState.Ptt : RadioState.On;
                break;
            case RadioSignal.Timeout when CanSend:
                Connection = RadioConnection.TimedOut;
                Status = PttActive ? RadioState.Ptt : RadioState.Off;
                break;
            case RadioSignal.PowerStarted when Connection == RadioConnection.TimedOut:
                Connection = RadioConnection.AwaitingResponse;
                Status = RadioState.On;
                break;
            case RadioSignal.PttDown:
                if (Connection == RadioConnection.Disconnected)
                {
                    Status = RadioState.Error;
                    break;
                }
                if (Connection == RadioConnection.TimedOut) Connection = RadioConnection.AwaitingResponse;
                if (!PttActive) Status = RadioState.Transmitting;
                PttActive = true;
                break;
            case RadioSignal.PttFailed:
                PttActive = false;
                Status = RadioState.Error;
                break;
            case RadioSignal.PttUp:
                PttActive = false;
                Status = CanSend ? RadioState.On : RadioState.Off;
                break;
        }
    }
}
