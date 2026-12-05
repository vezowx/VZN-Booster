using System;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Dns;

public interface IDnsProbe
{
	Task<DnsProbeResult> QueryAsync(string server, string name, TimeSpan timeout, CancellationToken ct);
}
