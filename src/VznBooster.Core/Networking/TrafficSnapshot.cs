namespace VznBooster.Core.Networking;

public sealed record TrafficSnapshot(long TotalSentBytes, long TotalReceivedBytes, double? SendBytesPerSecond, double? ReceiveBytesPerSecond, int TcpEstablished, int TcpListening);
