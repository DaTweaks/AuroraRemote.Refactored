namespace AuroraRemote.Core;

public enum CommandSource
{
    User,
    ExternalProgram,
    Timer,
    Radio,
    Connect,
    KeepAlive,
    ButtonByteA,
    ButtonByteB,
    VirtualPortPair,
    SerialInterface
}

public enum LogLevel { Debug, Information, Error }

public readonly record struct RadioLogEntry(
    CommandSource Source,
    LogLevel Level,
    string Message,
    AuroraButtons? Button = null,
    AuroraKeys? Key = null);
