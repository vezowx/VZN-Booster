using System;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public interface IPingProbe
{
	Task<ProbeResult> ProbeAsync(string host, TimeSpan timeout, CancellationToken ct);
}
