using System;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public sealed class IcmpPingProbe : IPingProbe
{
	public async Task<ProbeResult> ProbeAsync(string host, TimeSpan timeout, CancellationToken ct)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
		ct.ThrowIfCancellationRequested();
		using Ping ping = new Ping();
		try
		{
			PingReply pingReply = await ping.SendPingAsync(host, (int)timeout.TotalMilliseconds).ConfigureAwait(continueOnCapturedContext: false);
			if (pingReply.Status == IPStatus.Success)
			{
				return new ProbeResult(ProbeStatus.Reply, pingReply.RoundtripTime);
			}
			if (pingReply.Status == IPStatus.TimedOut)
			{
				return new ProbeResult(ProbeStatus.TimedOut, null);
			}
			return pingReply.Status.ToString().StartsWith("Destination", StringComparison.Ordinal) ? new ProbeResult(ProbeStatus.Unreachable, null) : new ProbeResult(ProbeStatus.Error, null);
		}
		catch (PingException ex) when (ex.InnerException is SocketException)
		{
			return new ProbeResult(ProbeStatus.NameResolutionFailed, null);
		}
		catch (PingException)
		{
			return new ProbeResult(ProbeStatus.Error, null);
		}
	}
}
