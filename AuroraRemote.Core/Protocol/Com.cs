using System;
using System.Collections.Generic;
using System.Text;

namespace AuroraRemote.Core
{
    internal sealed class Com
    {
        public byte[] rxArray = new byte[64];
        public bool firstByte = false;
        public bool lastByte = false;
        public bool controlStatus = false;


        public byte startByte = Convert.ToByte("0xff", 16);
        public byte controlByte = Convert.ToByte("0xe7", 16);
        public byte powerLedByte = Convert.ToByte("0xa7", 16);
        public byte maxByte = Convert.ToByte("0x10", 16);
        public byte zeroByte = Convert.ToByte("0x00", 16);
        public byte statusByte = Convert.ToByte("0x00", 16);

        public Int16 rxPrint = -1;
        public Int16 rxLength = 0;

        public Int16 GetBytesLength(byte[] byteArray, Int16 byteCount)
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
    	//	public void SetByte(byte[] byteArray, Int16 byteLength)
	//	{
	//		Com.startByte = byteArray[1];
	//		byte countByte = byteArray[2];
	//
    //        if (Com.startByte >= zeroByte && Com.startByte <= powerLedByte && Com.startByte + countByte <= 180 && countByte + 2 == byteLength)
    //        {
	//			Display.SetPixel(startByte, byteArray.Skip(3).ToArray());
	//		}
	//	}
    }
}
