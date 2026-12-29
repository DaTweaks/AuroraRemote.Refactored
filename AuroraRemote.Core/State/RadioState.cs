namespace AuroraRemote.Core;

public enum RadioState { Off, On, Ptt, Transmitting, Error, Start }
public enum RadioConnection { Disconnected, AwaitingResponse, Online, TimedOut }
internal enum RadioSignal { Connected, Disconnected, PacketReceived, Timeout, PowerStarted, PttDown, PttUp, PttFailed }
