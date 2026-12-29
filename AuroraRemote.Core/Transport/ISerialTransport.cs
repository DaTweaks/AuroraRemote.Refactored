namespace AuroraRemote.Core.Transport;

internal enum PortType { Radio, Ptt }

internal interface ISerialTransport : IDisposable
{
    event Action<byte[]>? BytesReceived;
    event Action<bool>? PinChanged;
    bool IsOpen { get; }
    bool RtsEnable { get; set; }
    bool DtrEnable { get; set; }
    bool BreakState { get; set; }
    void Open(string portName, PortType type);
    void Close();
    void Write(byte[] data);
}
