namespace VznBooster.Core.Networking;

public enum TcpProbeStatus
{
	Connected,
	TimedOut,
	Refused,
	NameResolutionFailed,
	Error
}
