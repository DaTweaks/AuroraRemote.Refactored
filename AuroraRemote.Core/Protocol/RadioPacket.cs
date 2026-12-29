namespace AuroraRemote.Core;

internal abstract record RadioPacket(ReadOnlyMemory<byte> Frame);
internal sealed record ControlPacket(ReadOnlyMemory<byte> Frame) : RadioPacket(Frame)
{
    public byte Status => Frame.Span[2];
}
internal sealed record DisplayPacket(ReadOnlyMemory<byte> Frame) : RadioPacket(Frame)
{
    public byte Address => Frame.Span[1];
    public ReadOnlyMemory<byte> Data => Frame[3..];
}
