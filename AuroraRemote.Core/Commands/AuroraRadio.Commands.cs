namespace AuroraRemote.Core
{
    public enum RadioState
    {
        Off,
        On,
        Ptt,
        Transmitting,
        Error,
        Start
    }
    public sealed partial class AuroraRadio
    {
        #region Communication to Radio
        private void KeySend(CommandSource source, byte[] command, bool powerPressed = false,
            AuroraButtons? button = null, AuroraKeys? key = null)
        {
            if (radioPort.IsOpen)
            {
                if (powerPressed && !TimerRadio.Enabled)
                {
                    RadioStatus(true);
                    radioPort.BreakState = true;
                    Thread.Sleep(700);
                    radioPort.BreakState = false;
                    RadioStatus(true);
                    TimerRadioAlive.Enabled = true;
                }
                else if (TimerRadio.Enabled)
                {
                    radioPort.Write(command);
                } else
                {
                    WriteLog(source, "Radio off. Press On!", LogLevel.Error, button, key);
                }

                if (LogCommands)
                {
                    WriteLog(source, BitConverter.ToString(command).Replace("-", " "), LogLevel.Debug, button, key);
                }
            }
            else
            {
                WriteLog(source, "Connection to Radio not open!", LogLevel.Error, button, key);
            }
        }
        private void SetPtt(bool pressed, CommandSource source)
        {
            RadioStatus(true, pressed);
            if (!radioPort.IsOpen) return;

            PttChanged?.Invoke(pressed);
            radioPort.RtsEnable = pressed;
            TimerPTT.Enabled = pressed;
            var command = RadioCommands.GetButtonBytes(pressed ? AuroraButtons.PTT : AuroraButtons.None);
            KeySend(source, command, button: AuroraButtons.PTT);
            if (LogPtt) WriteLog(source, pressed ? "PTT: on" : "PTT: off");
        }

        private void TimerPTToff()
        {
            // Send a PTT of via RTS
            SetPtt(false, CommandSource.Timer);
            TimerPTT.Enabled = false;
        }
        private void TimerRadioOff()
        {
            RadioStatus(false);
            TimerRadio.Enabled = false;
        }
        private void TimerRadioAliveCheck()
        {
            if (radioPort.IsOpen && TimerRadio.Enabled)
            {
                byte[] displayBackLight = new byte[] { 0x21, 0x02, 0x83, 0x83 };
                displayBackLight[3] = Com.StatusByte;
                KeySend(CommandSource.KeepAlive, displayBackLight);
            }
            TimerRadioAlive.Enabled = TimerRadio.Enabled;
        }
        #endregion Communication to Radio

        private void RadioStatus(bool active, bool send = false)
        {
            var state = GetRadioState(active, send);

            UpdateState(state);

            if (state == RadioState.Error)
                WriteLog(CommandSource.Radio, "Check comport!", LogLevel.Error);

            bool enabled = active || state == RadioState.Ptt;

            TimerRadio.Enabled = false;
            TimerRadio.Enabled = enabled;
            TimerRadioAlive.Enabled = enabled;
        }

        private RadioState GetRadioState(bool active, bool send)
        {
            return (radioPort.IsOpen, radioPort.RtsEnable, active, send) switch
            {
                (true, true, _, _) => RadioState.Ptt,
                (true, _, true, true) => RadioState.Transmitting,
                (false, _, true, true) => RadioState.Error,
                (true, _, true, _) => RadioState.On,
                _ => RadioState.Off
            };
        }
    }
}
