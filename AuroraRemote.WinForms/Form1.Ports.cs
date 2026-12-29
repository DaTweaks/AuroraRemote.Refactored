using System;
using System.Drawing;
using System.Windows.Forms;
using AuroraRemote.Core;

namespace AuroraRemote
{
    public partial class Form1
    {
        private bool ComPortON1()
        {
            try
            {
                SaveSettings();
                radio.Connect(ComPort1Number.Text);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "ComPortError Radio");
                return false;
            }
        }

        private bool ComPortON2()
        {
            try
            {
                radio.ConnectProgram(ComPort2Number.Text);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "ComPortError Program");
                return false;
            }
        }
    }
}
