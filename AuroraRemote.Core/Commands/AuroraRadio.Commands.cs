namespace AuroraRemote.Core
{
    public sealed partial class AuroraRadio
    {
        #region Communication to Radio
        private void KeySend(string sender, byte[] _key, bool powerPressed = false)
        {
            if (SerialPort1.IsOpen)
            {
                if (powerPressed && !TimerRadio.Enabled)
                {
                    RadioStatus(true);
                    SerialPort1.BreakState = true;
                    Thread.Sleep(700);
                    SerialPort1.BreakState = false;
                    RadioStatus(true);
                    TimerRadioAlive.Enabled = true;
                }
                else if (TimerRadio.Enabled)
                {
                    SerialPort1.Write(_key);
                } else
                {
                    DebugLogTextInsert(sender + ": ", "Radio off. Press On!");
                }

                if (LogCommands)
                {
                    DebugLogTextInsert(sender+": ", BitConverter.ToString(_key, 0, _key.Length).Replace("-", " "));
                }
            }
            else
            {
                DebugLogTextInsert(sender + ": ", "Connection to Radio not open!");
            }
        }
        private void FunctionPttRts(Boolean button, string sender)
        {
            byte[] pttOn  = RadioCommands.GetButtonBytes(AuroraButtons.PTT);
            byte[] pttOff = RadioCommands.GetButtonBytes(AuroraButtons.None);

            RadioStatus(true, button);

//            Invoke((MethodInvoker)delegate
//            {
                if (SerialPort1.IsOpen)
                {
                    if (button)
                    {
                        PttChanged?.Invoke(true);
                        SerialPort1.RtsEnable = true;
                        TimerPTT.Enabled = true;
                        KeySend("FunctionPttRts", pttOn);
                        if (LogPtt)
                        {
                            DebugLogTextInsert(sender, "PTT: on");
                        }
                    }
                    else
                    {
                        PttChanged?.Invoke(false);
                        SerialPort1.RtsEnable = false;
                        TimerPTT.Enabled = false;
                        KeySend("FunctionPttRts", pttOff);
                        if (LogPtt)
                        {
                            DebugLogTextInsert(sender, "PTT: off");
                        }
                    }

                }

//            });
        }
        private void TimerPTToff()
        {
            // Send a PTT of via RTS
            this.FunctionPttRts(false, "Timer");
            TimerPTT.Enabled = false;
        }
        private void TimerRadioOff()
        {
            RadioStatus(false);
            TimerRadio.Enabled = false;
        }
        private void TimerRadioAliveCheck()
        {
            if (SerialPort1.IsOpen && TimerRadio.Enabled)
            {
                byte[] displayBackLight = new byte[] { 0x21, 0x02, 0x83, 0x83 };
                displayBackLight[3] = Com.statusByte;
                KeySend("Alive", displayBackLight);
            }
            TimerRadioAlive.Enabled = TimerRadio.Enabled;
        }
        #endregion Communication to Radio

        private void RadioStatus(Boolean _status, Boolean _send=false)
        {
                //if (InvokeRequired)
                //{
                //    this.Invoke(new Action<Boolean, Boolean>(RadioStatus), new object[] { _status, _send });
                //    return;
                //}

                bool _comStatus = SerialPort1.IsOpen;
                bool _rtsStatus = SerialPort1.RtsEnable;

                if (_comStatus && _rtsStatus)
                {
                    PowerStatusTextUpdate("PTT");
                  //  PowerSend(true);
                    _status = true;
                }
                else if (_comStatus && _status && _send)
                {
                    PowerStatusTextUpdate("TXD");
                }
                else if (!_comStatus && _status && _send)
                {
                    PowerStatusTextUpdate("ERROR");
                    DebugLogTextInsert("ERROR: ", "Check comport!");
                }
                else if (_comStatus && _status && !_send)
                {
                    PowerStatusTextUpdate("ON");
                    //PowerSend(true);
                }
                else
                {
                    PowerStatusTextUpdate("OFF");
                    DisplayCleared?.Invoke(); 
                    //PowerSend(false);
                }
            TimerRadio.Enabled = false;
            TimerRadio.Enabled = _status;
            TimerRadioAlive.Enabled = _status;
        }
        //private void PowerSend(bool _status)
        //{
        // //   if (InvokeRequired)
        // //   {
        // //       this.Invoke(new Action<Boolean>(PowerSend), new object[] { _status });
        // //       return;
        // //   }
        //    bool _preStatus = TimerRadio.Enabled;
        //    bool _comStatus = SerialPort1.IsOpen;

        //    if (_comStatus && _status && _status != _preStatus)
        //    {
        //        //byte[] keyOn = new byte[] { 0x00, 0x21, 0x02, 0x85 };
        //        //KeySend("PowerSend", keyOn);
        //    }
        //    else if (_status != _preStatus)
        //    {
        //        DisplayCleared?.Invoke();
        //    }

        //}

    }
}
