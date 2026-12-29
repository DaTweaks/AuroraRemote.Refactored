namespace AuroraRemote.Core;

public sealed partial class AuroraRadio
{
    private const int PowerPulseMilliseconds = 700;
    private CancellationTokenSource? powerPulse;
    private Task powerTask = Task.CompletedTask;
    private bool releasePending;
    private bool powerHeld;

    public void Press(AuroraButtons button) => Button(button, true);
    public void Release(AuroraButtons button) => Button(button, false);
    public void Press(AuroraKeys key) => Button(key, true);
    public void Release(AuroraKeys key) => Button(key, false);
    public void StartTransmission() => SetPtt(true);
    public void StopTransmission() => SetPtt(false);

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
        var task = ButtonAsync(key, pressed);
        if (!task.IsCompletedSuccessfully) _ = ObservePowerAsync(task);
    }

    private async Task ObservePowerAsync(Task task)
    {
        try { await task; }
        catch (OperationCanceledException) { }
        catch (Exception ex) { Dispatch(() => WriteLog(CommandSource.User, ex.Message, LogLevel.Error)); }
    }

    public Task ButtonAsync(AuroraKeys key, bool pressed, CancellationToken cancellationToken = default)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            cancellationToken.ThrowIfCancellationRequested();
            if (key == AuroraKeys.Power)
            {
                if (powerPulse != null)
                {
                    releasePending = !pressed;
                    return powerTask;
                }
                if (pressed && state.Connection == RadioConnection.TimedOut)
                    return PowerOnAsync(cancellationToken);
                powerHeld = pressed;
                TimerRadioAlive.Enabled = !pressed && state.CanSend;
            }

            var command = RadioCommands.GetKeyBytes(pressed ? key : AuroraKeys.None);
            KeySend(CommandSource.User, command, key: key);
            return Task.CompletedTask;
        }
    }

    // Only wake an unresponsive radio. Pressing POWER on an active radio is a separate command.
    public Task PowerOnAsync(CancellationToken cancellationToken = default)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            cancellationToken.ThrowIfCancellationRequested();
            if (!radioPort.IsOpen) throw new InvalidOperationException("Radio port is closed.");
            if (powerPulse != null) return powerTask;
            if (state.CanSend || state.PttActive) return Task.CompletedTask;

            radioPort.BreakState = true;
            releasePending = false;
            powerPulse = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            powerTask = FinishPulseAsync(powerPulse);
            return powerTask;
        }
    }

    private async Task FinishPulseAsync(CancellationTokenSource pulse)
    {
        using (pulse)
        {
            try
            {
                await Task.Delay(PowerPulseMilliseconds, pulse.Token);
            }
            finally
            {
                lock (gate)
                {
                    if (powerPulse == pulse)
                    {
                        powerPulse = null;
                        radioPort.BreakState = false;
                        if (!pulse.IsCancellationRequested)
                        {
                            Transition(RadioSignal.PowerStarted);
                            if (releasePending)
                                KeySend(CommandSource.User, RadioCommands.GetKeyBytes(AuroraKeys.None), key: AuroraKeys.Power);
                        }
                    }
                }
            }
        }
    }

    private void CancelPowerPulse()
    {
        powerHeld = false;
        if (powerPulse == null) return;
        var pulse = powerPulse;
        powerPulse = null;
        pulse.Cancel();
        if (radioPort.IsOpen) radioPort.BreakState = false;
    }

    private void KeySend(CommandSource source, byte[] command, AuroraButtons? button = null,
        AuroraKeys? key = null, bool pttCommand = false)
    {
        if (!radioPort.IsOpen)
            WriteLog(source, "Connection to Radio not open!", LogLevel.Error, button, key);
        else if (powerPulse != null || (!state.CanSend && !pttCommand))
            WriteLog(source, "Radio off. Press On!", LogLevel.Error, button, key);
        else
        {
            radioPort.Write(command);
            if (LogCommands) WriteLog(source, Hex(command), LogLevel.Debug, button, key);
        }
    }

    private void SetPtt(bool pressed, CommandSource source)
    {
        if (!radioPort.IsOpen)
        {
            Transition(pressed ? RadioSignal.PttDown : RadioSignal.PttUp);
            if (pressed) WriteLog(source, "Check comport!", LogLevel.Error);
            return;
        }
        if (powerPulse != null) return;

        try
        {
            radioPort.RtsEnable = pressed;
            TimerPTT.Enabled = pressed;
            var command = RadioCommands.GetButtonBytes(pressed ? AuroraButtons.PTT : AuroraButtons.None);
            KeySend(source, command, button: AuroraButtons.PTT, pttCommand: true);
        }
        catch
        {
            // A failed serial write must never leave the transmit line asserted.
            TimerPTT.Enabled = false;
            try { radioPort.RtsEnable = false; }
            finally
            {
                Transition(RadioSignal.PttFailed);
                PttChanged?.Invoke(false);
            }
            throw;
        }
        Transition(pressed ? RadioSignal.PttDown : RadioSignal.PttUp);
        PttChanged?.Invoke(pressed);
        if (LogPtt) WriteLog(source, pressed ? "PTT: on" : "PTT: off");
    }

    private void SendKeepAlive()
    {
        if (state.CanSend && radioPort.IsOpen && powerPulse == null)
            KeySend(CommandSource.KeepAlive, [0x21, 0x02, 0x83, lastControlStatus]);
    }

    private void Transition(RadioSignal signal)
    {
        if (signal == RadioSignal.Timeout) parser.Reset();
        var previous = state.Status;
        state.Apply(signal);
        TimerRadio.Enabled = false;
        TimerRadio.Enabled = state.CanSend;
        TimerRadioAlive.Enabled = state.CanSend && !powerHeld && signal != RadioSignal.Connected;
        if (state.Status != previous) StatusChanged?.Invoke(state.Status);
    }
}
