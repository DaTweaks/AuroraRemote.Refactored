namespace AuroraRemote.Core
{
    public enum AuroraButtons : byte
    {
        None = 0x00,
        Zero = 0x8C,
        One = 0x87,
        Two = 0x86,
        Three = 0x85,
        Four = 0x8B,
        Five = 0x8A,
        Six = 0x89,
        Seven = 0x8F,
        Eight = 0x8E,
        Nine = 0x8D,
        A = 0x83,
        B = 0x82,
        C = 0x81,
        D = 0x80,
        M = 0x90,
        S = 0x92,
        Hash = 0x91,
        Star = 0x93,
        Enter = 0x88,
        LS = 0x84,
        Alarm = 0x94,
        PTT = 0x95,
        On = 0x96,
        Up = 0x99,
        Down = 0x9A
    }

    public enum AuroraKeys : byte
    {
        None = 0x00,
        Switch1 = 0x01,
        Switch2 = 0x02,
        Switch3 = 0x04,
        Power = 0x08,
        Emergency = 0x10,
        ServiceMode = 0x18
    }

    public static class RadioCommands
    {
        public static byte[] GetButtonBytes(AuroraButtons button) => [0x21, 0x02, 0x00, (byte)button];

        public static byte[] GetKeyBytes(AuroraKeys key) => [0x21, 0x02, (byte)key, 0xFF];
	}
}
