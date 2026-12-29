namespace AuroraRemote.Core;

public sealed partial class AuroraRadio
{
    private byte lastControlStatus;

    private void Receive(byte[] data)
    {
        if (LogReceived && data.Length != 0)
            WriteLog(CommandSource.Radio, "Com1 RX: " + Hex(data), LogLevel.Debug);
        parser.Feed(data);
    }

    private void OnPacket(RadioPacket packet)
    {
        if (DumpPackets) Dump(packet.Frame);
        switch (packet)
        {
            case ControlPacket control:
                lastControlStatus = control.Status;
                break;
            case DisplayPacket display:
                DisplayChanged?.Invoke(new DisplayUpdate(display.Address, display.Data));
                break;
        }
        if (radioPort.IsOpen && !disposed) Transition(RadioSignal.PacketReceived);
    }

    // Some radios also send channel and reference data between FF frames.
    private void OnUnframed(ReadOnlyMemory<byte> data)
    {
        string? text = data.Length switch
        {
            37 => $"Channel: {data.Span[24]:X2}",
            12 => "Ref. code: " + Hex(data.Span),
            _ when data.Length > 1 && data.Span[1] == 0xDE => null,
            _ => "New code: " + Hex(data.Span)
        };
        if (text != null) WriteLog(CommandSource.Radio, text, LogLevel.Debug);
        if (DumpPackets) Dump(data);
    }

    private void Dump(ReadOnlyMemory<byte> data) =>
        WriteLog(CommandSource.Radio, "Dump: " + Hex(data.Span), LogLevel.Debug);

    private static string Hex(ReadOnlySpan<byte> data) => BitConverter.ToString(data.ToArray()).Replace("-", " ");
}
