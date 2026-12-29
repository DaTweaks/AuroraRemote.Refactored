namespace AuroraRemote.Core;

internal sealed class PacketParser
{
    private const byte Start = 0xFF;
    private const byte Control = 0xE7;
    private const int HeaderSize = 3;
    private const int MaxPayload = 16;
    private readonly byte[] frame = new byte[HeaderSize + MaxPayload];
    private readonly byte[] unframed = new byte[64];
    private int count, unframedCount;

    public event Action<RadioPacket>? PacketReceived;
    public event Action<ReadOnlyMemory<byte>>? UnframedReceived;
    public event Action<ReadOnlyMemory<byte>>? InvalidHeader;

    public void Reset() => count = unframedCount = 0;

    public void Feed(ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
        {
            if (count == 0)
            {
                if (value != Start)
                {
                    if (unframedCount == unframed.Length) FlushUnframed();
                    unframed[unframedCount++] = value;
                    continue;
                }
                FlushUnframed();
            }

            // FF is legal inside the payload and as a control status.
            frame[count++] = value;
            if (count < HeaderSize) continue;
            bool control = frame[1] == Control;
            if (!control && frame[2] > MaxPayload)
            {
                var invalid = frame[..HeaderSize];
                // A new header may already have started inside the bad header.
                count = frame[1] == Start ? 2 : value == Start ? 1 : 0;
                if (count == 2) frame[1] = value;
                InvalidHeader?.Invoke(invalid);
                continue;
            }
            if (!control && count < HeaderSize + frame[2]) continue;

            var complete = frame[..count];
            count = 0;
            PacketReceived?.Invoke(control ? new ControlPacket(complete) : new DisplayPacket(complete));
        }
    }

    private void FlushUnframed()
    {
        if (unframedCount == 0) return;
        var data = unframed[..unframedCount];
        unframedCount = 0;
        UnframedReceived?.Invoke(data);
    }
}
