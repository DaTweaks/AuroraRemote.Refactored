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


        public const byte StartByte = 0xFF;
        public const byte ControlByte = 0xE7;
        private const byte PowerLedByte = 0xA7;
        private const byte MaxByte = 0x10;
        private const byte ZeroByte = 0x00;
        public byte StatusByte = 0x00;

        public int rxPrint = -1;
        public int rxLength = 0;

        public int GetPacketEndIndex(byte[] buffer, int currentIndex)
        {
            if (currentIndex < 2)
                return 9;

            if (buffer[1] == ControlByte)
                return 2;

            if (currentIndex >= 60 || buffer[2] > MaxByte)
                return -1;

            return buffer[2] + 2;
        }
    }
}
