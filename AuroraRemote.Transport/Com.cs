using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace AuroraRemote.Transport
{
    class Com
    {
        public static byte[] rxArray = new byte[64];
        public static bool firstByte = false;
        public static bool lastByte = false;
        public static bool controlStatus = false;


        public static byte startByte = Convert.ToByte("0xff", 16);
        public static byte controlByte = Convert.ToByte("0xe7", 16);
        public static byte powerLedByte = Convert.ToByte("0xa7", 16);
        public static byte maxByte = Convert.ToByte("0x10", 16);
        public static byte zeroByte = Convert.ToByte("0x00", 16);
        public static byte statusByte = Convert.ToByte("0x00", 16);
        public static string statusText = "START";
        public static Color statusColor = Color.Black;

        public static Int16 rxPrint = -1;
        public static Int16 rxLength = 0;

        public static Int16 GetBytesLength(byte[] byteArray, Int16 byteCount)
        {
            Int16 length = 9;

            if (byteCount >= 2)
            {
                if (byteArray[1] == controlByte)
                {
                    length = 2;
                }
                else if (byteCount >= 60 || byteArray[2] >= 60)
                {
                    length = -1;
                }
                else if (byteArray[1] >= zeroByte && byteArray[2] <= maxByte)
                {
                    length = Convert.ToInt16(byteArray[2]);
                    length += 2;
                }
                else
                {
                    length = -1;
                }

            }
            return length;
        }
    }
}
