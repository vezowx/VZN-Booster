using System;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public interface ITcpProbe
{
	Task<TcpProbeResult> ConnectAsync(string host, int port, TimeSpan timeout, CancellationToken ct);
}
