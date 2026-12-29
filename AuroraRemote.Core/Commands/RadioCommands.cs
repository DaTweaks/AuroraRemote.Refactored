namespace AuroraRemote.Core
{
    public static class RadioCommands
    {
        public static byte[] GetButtonBytes(AuroraButtons button) => [0x21, 0x02, 0x00, (byte)button];

        public static byte[] GetKeyBytes(AuroraKeys key) => [0x21, 0x02, (byte)key, 0xFF];
	}
}
