using System.Diagnostics;
using System.IO.Ports;

namespace AuroraRemote.Core.Transport;

internal sealed class SerialPorts : ISerialTransport
{
    private readonly SerialPort port = new()
    {
        ReadTimeout = 1000, WriteTimeout = 1000, BaudRate = 9600
    };
    public event Action<byte[]>? BytesReceived;
    public event Action<bool>? PinChanged;
    public bool IsOpen => port.IsOpen;
    public bool RtsEnable { get => port.RtsEnable; set => port.RtsEnable = value; }
    public bool DtrEnable { get => port.DtrEnable; set => port.DtrEnable = value; }
    public bool BreakState { get => port.BreakState; set => port.BreakState = value; }
    public static string[] GetPortNames() => SerialPort.GetPortNames();

    public void Open(string portName, PortType type)
    {
        port.PortName = portName;
        port.Open();
        try
        {
            port.DiscardInBuffer();
            port.DiscardOutBuffer();
            if (type == PortType.Radio) port.DataReceived += Read;
            else port.PinChanged += OnPinChanged;
        }
        catch
        {
            Close();
            throw;
        }
    }

    private void Read(object sender, SerialDataReceivedEventArgs e)
    {
        try
        {
            while (port.IsOpen && port.BytesToRead > 0)
            {
                var buffer = new byte[Math.Min(4096, port.BytesToRead)];
                int count = port.Read(buffer, 0, buffer.Length);
                if (count == 0) break;
                BytesReceived?.Invoke(buffer[..count]);
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or TimeoutException)
        {
            Debug.WriteLine(ex);
        }
    }

    private void OnPinChanged(object sender, SerialPinChangedEventArgs e)
    {
        if (port.IsOpen) PinChanged?.Invoke(port.CtsHolding);
    }

    public void Write(byte[] data) => port.Write(data, 0, data.Length);

    public void Close()
    {
        port.DataReceived -= Read;
        port.PinChanged -= OnPinChanged;
        port.Close();
    }

    public void Dispose()
    {
        Close();
        port.Dispose();
    }
}
