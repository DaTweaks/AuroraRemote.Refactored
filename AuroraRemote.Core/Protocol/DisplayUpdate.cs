namespace AuroraRemote.Core;

/// <summary>A contiguous block of display memory received from the radio.</summary>
public readonly record struct DisplayUpdate(byte StartAddress, ReadOnlyMemory<byte> Data);
