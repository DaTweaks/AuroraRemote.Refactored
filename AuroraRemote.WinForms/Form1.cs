using AuroraRemote.Core;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
//using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
//using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.IO;

namespace AuroraRemote
{

    public partial class Form1 : Form
    {
        private void Form1_Load(object sender, EventArgs e)
        {
            ToolTip ToolTip1 = new ToolTip();
            ToolTip1.SetToolTip(this.com0comButton, "com0com");
            ToolTip1.SetToolTip(this.SoundButton, "Sound control");
            ToolTip1.SetToolTip(this.DeviceButton, "Device manager");
            ToolTip1.SetToolTip(this.Taskmgr_button, "Task manager");


            radio = new AuroraRadio(SynchronizationContext.Current);
            radio.Log += OnRadioLog;
            radio.DisplayChanged += UpdateDisplay;
            radio.StatusChanged += OnStatusChanged;
            radio.PttChanged += pressed =>
            {
                button_PTT.BackColor = pressed ? Color.Red : default;
                if (!pressed) button_PTT.UseVisualStyleBackColor = true;
            };
            Disposed += (_, _) => radio.Dispose();
            debugBox.CheckedChanged += UpdateLogging;
            PTTLogBox.CheckedChanged += UpdateLogging;
            comRxBox.CheckedChanged += UpdateLogging;
            DumpData.CheckedChanged += UpdateLogging;
            UpdateLogging(this, EventArgs.Empty);
            ComPortListUpdate("Start");
            this.Text = Version.NameAndNumber;
            GetSettings();

        }
        public Form1()
        {
            InitializeComponent();
            BindRadioButtons();
            Display.SetDisplay(85, 20, 10);
            DisplayPictureBox.Size = new Size(Display.Width, Display.Height);
            this.Controls.Add(DisplayPictureBox);
            DisplayClear();
    

            //Hide tabs. DoubleClick on logo to activate them
            tabControl1.TabPages.Remove(tabPage3);
            tabControl1.TabPages.Remove(tabPage4);
            tabControl1.TabPages.Remove(tabPage5);
        }
        private void SaveSettings()
        {
            try
            {
                Properties.Settings.Default.ComPortNumber1 = ComPort1Number.Text;
                Properties.Settings.Default.ComPortNumber2 = ComPort2Number.Text;
                Properties.Settings.Default.Ptt_timeout = radio.PttTimeoutMilliseconds / 1000;
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("SaveSettings: " + ex.Message);
                MessageBox.Show(ex.Message, "SaveSettings");
            }
        }
        private void GetSettings()
        {
                try
                {
                    ComPort1Number.Text = global::AuroraRemote.Properties.Settings.Default.ComPortNumber1;
                    ComPort2Number.Text = global::AuroraRemote.Properties.Settings.Default.ComPortNumber2;

                    if (global::AuroraRemote.Properties.Settings.Default.Ptt_timeout != 0)
                    {
                        textBox_Ptt_timeout.Text = global::AuroraRemote.Properties.Settings.Default.Ptt_timeout.ToString();
                        radio.PttTimeoutMilliseconds = global::AuroraRemote.Properties.Settings.Default.Ptt_timeout * 1000;
                    }
                    else
                    {
                        textBox_Ptt_timeout.Text = "300";
                        radio.PttTimeoutMilliseconds = 300 * 1000;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("GetSettings: " + ex.Message);
                    MessageBox.Show(ex.Message, "GetSettings");
                }
        }

        private AuroraRadio radio;
        private void UpdateLogging(object sender, EventArgs e)
        {
            radio.LogCommands = debugBox.Checked;
            radio.LogPtt = PTTLogBox.Checked;
            radio.LogReceived = comRxBox.Checked;
            radio.DumpPackets = DumpData.Checked;
        }
        private void ComPortListUpdate(string program)
        {
            ComPort1Number.Items.Clear();
            ComPort2Number.Items.Clear();

            ComPort1Number.Sorted = true;
            ComPort2Number.Sorted = true;

            ComPort1Number.Items.AddRange(AuroraRadio.GetPortNames());
            ComPort2Number.Items.AddRange(AuroraRadio.GetPortNames());

            radio.ListDevices();
            DebugLogTextInsert(program, "Check Comport");
        }

        #region FormBody
        private readonly Dictionary<Button, Action<bool>> buttonActions = new();

        private void BindRadioButtons()
        {
            buttonActions.Add(button_0, pressed => radio.Button(AuroraButtons.Zero, pressed));
            buttonActions.Add(button_1, pressed => radio.Button(AuroraButtons.One, pressed));
            buttonActions.Add(button_2, pressed => radio.Button(AuroraButtons.Two, pressed));
            buttonActions.Add(button_3, pressed => radio.Button(AuroraButtons.Three, pressed));
            buttonActions.Add(button_4, pressed => radio.Button(AuroraButtons.Four, pressed));
            buttonActions.Add(button_5, pressed => radio.Button(AuroraButtons.Five, pressed));
            buttonActions.Add(button_6, pressed => radio.Button(AuroraButtons.Six, pressed));
            buttonActions.Add(button_7, pressed => radio.Button(AuroraButtons.Seven, pressed));
            buttonActions.Add(button_8, pressed => radio.Button(AuroraButtons.Eight, pressed));
            buttonActions.Add(button_9, pressed => radio.Button(AuroraButtons.Nine, pressed));
            buttonActions.Add(button_A, pressed => radio.Button(AuroraButtons.A, pressed));
            buttonActions.Add(button_B, pressed => radio.Button(AuroraButtons.B, pressed));
            buttonActions.Add(button_C, pressed => radio.Button(AuroraButtons.C, pressed));
            buttonActions.Add(button_D, pressed => radio.Button(AuroraButtons.D, pressed));
            buttonActions.Add(button_M, pressed => radio.Button(AuroraButtons.M, pressed));
            buttonActions.Add(button_S, pressed => radio.Button(AuroraButtons.S, pressed));
            buttonActions.Add(button_Hash, pressed => radio.Button(AuroraButtons.Hash, pressed));
            buttonActions.Add(button_Star, pressed => radio.Button(AuroraButtons.Star, pressed));
            buttonActions.Add(button_Down, pressed => radio.Button(AuroraButtons.Down, pressed));
            buttonActions.Add(button_ENT, pressed => radio.Button(AuroraButtons.Enter, pressed));
            buttonActions.Add(button_HGT, pressed => radio.Button(AuroraButtons.LS, pressed));
            buttonActions.Add(button_UP, pressed => radio.Button(AuroraButtons.Up, pressed));
            buttonActions.Add(button_ON, HandlePower);
            buttonActions.Add(button_EM, pressed => radio.Button(AuroraKeys.Emergency, pressed));
            buttonActions.Add(ServiceMode, pressed => radio.Button(AuroraKeys.ServiceMode, pressed));
        }

        private async void HandlePower(bool pressed)
        {
            try { await radio.ButtonAsync(AuroraKeys.Power, pressed); }
            catch (OperationCanceledException) { } // Disconnected during the wake pulse.
            catch (Exception ex) { DebugLogTextInsert("POWER", ex.Message); }
        }

        private void ButtonDown(object sender, EventArgs e) => buttonActions[(Button)sender](true);
        private void ButtonUp(object sender, EventArgs e) => buttonActions[(Button)sender](false);

        private void LogoDoubleClick(object sender, EventArgs e)
        {
            if (tabControl1.TabCount > 2)
            {
                tabControl1.TabPages.Remove(tabPage3);
                tabControl1.TabPages.Remove(tabPage4);
                tabControl1.TabPages.Remove(tabPage5);
            }
            else
            {
                tabControl1.TabPages.Add(tabPage3);
                tabControl1.TabPages.Add(tabPage4);
                tabControl1.TabPages.Add(tabPage5);
            }
        }
        #endregion FormBody

        #region FormTab - Operating
        private void RefreshButton_Click(object sender, EventArgs e)
        {
            ComPortListUpdate("Button");
        }
        private void ComPort1Connect_Click(object sender, EventArgs e)
        {
           ComPort1Status(ComPortON1());
        }
        private void ComPort1Disconnect_Click(object sender, EventArgs e)
        {
            radio.Disconnect();
            ComPort1Status(false);
        }
        private void ComPort2Connect_Click(object sender, EventArgs e)
        {
            ComPort2Status(ComPortON2());
        }
        private void ComPort2Disconnect_Click(object sender, EventArgs e)
        {
            radio.DisconnectProgram();
            ComPort2Status(false);
        }
        private void ComPort1Status(bool status)
        {
            ComPort1Connect.Enabled = !status;
            ComPort1Disconnect.Enabled = status;
            ComPort1ConnectB.Enabled = !status;
            ComPort1DisconnectB.Enabled = status;
            ComPort1Number.Enabled = !status;

            vpp_0v.Enabled = status;
            vpp_12v.Enabled = status;
            vpp_13v.Enabled = status;
            vpp_0v.Checked = true;
        }
        private void ComPort2Status(bool status)
        {
            ComPort2Connect.Enabled = !status;
            ComPort2Disconnect.Enabled = status;
            ComPort2Number.Enabled = !status;
        }
        private void Com0ComButton_Click(object sender, EventArgs e)
        {
            string pathx86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)") + @"\com0com\setupg.exe";
            string pathx64 = Environment.GetEnvironmentVariable("ProgramFiles") + @"\com0com\setupg.exe";
            string path ="";

            if (File.Exists(pathx86)) { path = pathx86; }
            else if (File.Exists(pathx64)) { path = pathx64; }
            else MessageBox.Show("Cannot find com0com, maybe it not installed?", "com0com");

            try
            {
                if (path.Length > 2) {Process.Start(path);}
            }
            catch (Exception ex)
            {
                Debug.WriteLine("com0com: " + ex.Message);
                MessageBox.Show(ex.Message, "com0com");
            }
        }
        private void SoundButton_Click(object sender, EventArgs e)
        {
            Process.Start("mmsys.cpl");
        }
        private void DeviceButton_Click(object sender, EventArgs e)
        {
            Process.Start("devmgmt.msc");
        }
        private void Taskmgr_button_Click(object sender, EventArgs e)
        {
            Process.Start("Taskmgr.exe");
        }
        private void ButtonDownPTT(object sender, KeyEventArgs e)
        {
            radio.SetPtt(true);
        }
        private void ButtonUpPTT(object sender, KeyEventArgs e)
        {
            radio.SetPtt(false);
        }
        private void ButtonDownPTT(object sender, MouseEventArgs e)
        {
            radio.SetPtt(true);
        }
        private void ButtonUpPTT(object sender, MouseEventArgs e)
        {
            radio.SetPtt(false);
        }
        private void OnStatusChanged(RadioState state)
        {
            if (state == RadioState.Off) DisplayClear();

            (powerStatus.Text, powerStatus.ForeColor) = state switch
            {
                RadioState.Start => ("START", Color.Black),
                RadioState.On => ("ON", Color.Green),
                RadioState.Off => ("OFF", Color.Black),
                RadioState.Ptt => ("PTT", Color.Red),
                RadioState.Transmitting => ("TXD", Color.Green),
                RadioState.Error => ("ERROR", Color.Orange),
                _ => throw new ArgumentOutOfRangeException(nameof(state))
            };
        }
        #endregion FormTab - Operating

        #region FormTab - Log
        private void TrashButton_Click(object sender, EventArgs e)
        {
            DebugLogRemoveLines(0);
        }
        private void OnRadioLog(RadioLogEntry entry)
        {
            string label = entry.Source switch
            {
                CommandSource.VirtualPortPair => "com0com",
                CommandSource.SerialInterface => "Serial interface",
                CommandSource.ExternalProgram => "Program",
                CommandSource.User => "Button",
                CommandSource.Connect => "ComPortON1",
                CommandSource.KeepAlive => "Alive",
                _ => entry.Source.ToString()
            };
            if (entry.Button is { } button) label += $"-{button}";
            if (entry.Key is { } key) label += $"-{key}";
            if (entry.Level == LogLevel.Error) label = $"ERROR ({label})";
            DebugLogTextInsert(label, entry.Message);
        }

        private void DebugLogTextInsert(string program, string text)
        {
            if (logActiveBox.Checked)
            {
                if (InvokeRequired)
                {
                    this.Invoke(new Action<string, string>(DebugLogTextInsert), new object[] { program, text });
                    return;
                }
                if (timeStampBox.Checked)
                {
                    textBox1.Text = textBox1.Text.Insert(0, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " - " + program + " : " + text + "\r\n");
                }
                else
                {
                    textBox1.Text = textBox1.Text.Insert(0, text + "\r\n");
                }
                DebugLogRemoveLines(int.Parse(LogLinesBox.Text));
            }
        }
        private void DebugLogRemoveLines(int rows)
        {
            if (textBox1.Lines.Length > rows)
            {
                textBox1.Lines = textBox1.Lines.Take(rows).ToArray();
            }
        }
        #endregion FormTab - Log

        #region FormTab - Settings
        private void ButtonByteA_Click(object sender, EventArgs e)
        {
            byte[] inputString = new byte[] { 0x00, 0x00, 0x00, 0x00 };

            inputString[0] = byte.Parse(textBox_byte_0a.Text, NumberStyles.AllowHexSpecifier);
            inputString[1] = byte.Parse(textBox_byte_1a.Text, NumberStyles.AllowHexSpecifier);
            inputString[2] = byte.Parse(textBox_byte_2a.Text, NumberStyles.AllowHexSpecifier);
            inputString[3] = byte.Parse(textBox_byte_3a.Text, NumberStyles.AllowHexSpecifier);

            radio.Send(CommandSource.ButtonByteA, inputString);
        }
        private void ButtonByteB_Click(object sender, EventArgs e)
        {
            byte[] inputString = new byte[] { 0x00, 0x00, 0x00, 0x00 };

            inputString[0] = byte.Parse(textBox_byte_0b.Text, NumberStyles.AllowHexSpecifier);
            inputString[1] = byte.Parse(textBox_byte_1b.Text, NumberStyles.AllowHexSpecifier);
            inputString[2] = byte.Parse(textBox_byte_2b.Text, NumberStyles.AllowHexSpecifier);
            inputString[3] = byte.Parse(textBox_byte_3b.Text, NumberStyles.AllowHexSpecifier);

            radio.Send(CommandSource.ButtonByteB, inputString);
        }
        #endregion FormTab - Settings

        #region FormTab - Programminginterface
        private void VPP_0v_CheckedChanged(object sender, EventArgs e)
        {
            radio?.SetProgrammingVoltage(vpp_13v.Checked ? 13 : vpp_12v.Checked ? 12 : 0);
        }
        #endregion FormTab - Programminginterface

    }
}
