namespace VznBooster.Core.Networking;

public interface ITrafficSource
{
	(long Sent, long Received) ReadTotals();

	int CountTcpEstablished();

	int CountTcpListening();
}
