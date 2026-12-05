using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Dns;
using VznBooster.Core.Tweaker;

namespace VznBooster.Core.Networking;

public sealed class NetworkDiagnosticService
{
	public const double GatewayLossProblemPercent = 5.0;

	public const double GatewayLatencyWarningMs = 30.0;

	public const double GatewayJitterWarningMs = 15.0;

	public const double DnsSlowWarningMs = 100.0;

	public const string DnsTestDomain = "example.com";

	private readonly IAdapterSource _adapters;

	private readonly PingTestService _ping;

	private readonly IDnsProbe _dns;

	private readonly IRegistryAccessor _registry;

	public NetworkDiagnosticService(IAdapterSource adapters, PingTestService ping, IDnsProbe dns, IRegistryAccessor registry)
	{
		_adapters = adapters ?? throw new ArgumentNullException("adapters");
		_ping = ping ?? throw new ArgumentNullException("ping");
		_dns = dns ?? throw new ArgumentNullException("dns");
		_registry = registry ?? throw new ArgumentNullException("registry");
	}

	public async Task<ConnectionSnapshot> CaptureAsync(CancellationToken ct = default(CancellationToken))
	{
		IReadOnlyList<NetworkAdapterInfo> list = await Task.Run(() => _adapters.ReadAll(), ct).ConfigureAwait(continueOnCapturedContext: false);
		NetworkAdapterInfo active = list.FirstOrDefault((NetworkAdapterInfo a) => a.Status == "Up" && a.Gateways.Any(IsUsableIPv4));
		LatencyStats gateway = null;
		LatencyStats dns = null;
		bool dnsServerFound = false;
		if ((object)active != null)
		{
			string target = active.Gateways.First(IsUsableIPv4);
			gateway = (await _ping.RunAsync(target, 5, TimeSpan.FromMilliseconds(200.0), TimeSpan.FromSeconds(2.0), ct).ConfigureAwait(continueOnCapturedContext: false)).Stats;
			string server = active.DnsServers.FirstOrDefault(IsUsableIPv4);
			if (server != null)
			{
				dnsServerFound = true;
				List<double?> samples = new List<double?>();
				for (int i = 0; i < 3; i++)
				{
					ct.ThrowIfCancellationRequested();
					DnsProbeResult dnsProbeResult = await _dns.QueryAsync(server, "example.com", TimeSpan.FromSeconds(2.0), ct).ConfigureAwait(continueOnCapturedContext: false);
					samples.Add((dnsProbeResult.Status == DnsProbeStatus.Answered) ? dnsProbeResult.Ms : null);
				}
				dns = LatencyStats.FromSamples(samples);
			}
		}
		ProxySettings proxy = ProxyReader.Read(_registry);
		return new ConnectionSnapshot(DateTimeOffset.UtcNow, (object)active != null, gateway, dns, dnsServerFound, proxy, VpnProxyDetector.Evaluate(list, proxy));
	}

	public static IReadOnlyList<NetworkFinding> Evaluate(ConnectionSnapshot s)
	{
		ArgumentNullException.ThrowIfNull(s, "s");
		List<NetworkFinding> list = new List<NetworkFinding>();
		string[] suggestedFixIds = Array.Empty<string>();
		if (!s.HasGateway)
		{
			list.Add(new NetworkFinding("no-gateway", FindingSeverity.Problem, "No connection to an IPv4 gateway", "No active adapter with an IPv4 gateway was found. Check the cable, Wi-Fi and router. No automatic fix applies.", suggestedFixIds));
		}
		LatencyStats gateway = s.Gateway;
		if ((object)gateway != null)
		{
			if (gateway.Received == 0)
			{
				list.Add(new NetworkFinding("gateway-silent", FindingSeverity.Warning, "The gateway did not answer ping", $"{gateway.Sent} attempts without a reply. Some routers block ICMP. This alone does not prove a lack of connectivity.", suggestedFixIds));
			}
			else
			{
				if (gateway.LossPercent >= 5.0)
				{
					list.Add(new NetworkFinding("gateway-loss", FindingSeverity.Problem, "Packet loss to the gateway", $"{gateway.LossPercent:0.#}% loss ({gateway.Received}/{gateway.Sent} replies). Likely local cause: Wi-Fi, cable or router.", suggestedFixIds));
				}
				else if (gateway.LossPercent > 0.0)
				{
					list.Add(new NetworkFinding("gateway-loss-minor", FindingSeverity.Warning, "Occasional packet loss to the gateway", $"{gateway.LossPercent:0.#}% loss ({gateway.Received}/{gateway.Sent} replies). A short measurement is not conclusive.", suggestedFixIds));
				}
				double? avgMs = gateway.AvgMs;
				if (avgMs.HasValue)
				{
					double valueOrDefault = avgMs.GetValueOrDefault();
					if (valueOrDefault > 30.0)
					{
						list.Add(new NetworkFinding("gateway-latency", FindingSeverity.Warning, "High latency to the gateway", $"Average of {valueOrDefault:0.0} ms to the router (on a local network it is usually much lower). On Wi-Fi, weak signal or congestion can explain it.", suggestedFixIds));
					}
				}
				avgMs = gateway.JitterMs;
				if (avgMs.HasValue)
				{
					double valueOrDefault2 = avgMs.GetValueOrDefault();
					if (valueOrDefault2 > 15.0)
					{
						list.Add(new NetworkFinding("gateway-jitter", FindingSeverity.Warning, "High latency variation (jitter) to the gateway", $"Jitter of {valueOrDefault2:0.0} ms. This can point to Wi-Fi interference or a busy local network.", suggestedFixIds));
					}
				}
			}
		}
		LatencyStats dns = s.Dns;
		if ((object)dns != null)
		{
			if (dns.Received == 0)
			{
				list.Add(new NetworkFinding("dns-fail", FindingSeverity.Problem, "The configured DNS server did not answer", $"{dns.Sent} queries without a reply. If the gateway connection is good, flushing the DNS cache can help. Renewing DHCP is the next step.", new string[2] { "net.dns-flush", "net.dhcp-renew" }));
			}
			else if (dns.Received < dns.Sent)
			{
				list.Add(new NetworkFinding("dns-partial", FindingSeverity.Warning, "The DNS server dropped queries", $"{dns.Received}/{dns.Sent} replies.", new string[1] { "net.dns-flush" }));
			}
			else
			{
				double? avgMs = dns.AvgMs;
				if (avgMs.HasValue)
				{
					double valueOrDefault3 = avgMs.GetValueOrDefault();
					if (valueOrDefault3 > 100.0)
					{
						list.Add(new NetworkFinding("dns-slow", FindingSeverity.Warning, "Slow DNS server", $"Average of {valueOrDefault3:0.0} ms per query. Use \"Compare DNS\" to see whether another server answers faster. This affects name resolution, not match ping.", suggestedFixIds));
					}
				}
			}
		}
		else if (s.HasGateway && !s.DnsServerFound)
		{
			list.Add(new NetworkFinding("dns-none", FindingSeverity.Info, "No IPv4 DNS server found on the active adapter", "The DNS test did not run.", suggestedFixIds));
		}
		foreach (VpnProxyFinding finding in s.VpnProxy.Findings)
		{
			switch (finding.Category)
			{
			case VpnProxyCategory.VpnConnectedLikely:
			case VpnProxyCategory.VpnPossibleUnconfirmed:
				list.Add(new NetworkFinding("vpn", FindingSeverity.Info, "Possible VPN", finding.Detail + " Latency results reflect the path through the VPN.", suggestedFixIds));
				break;
			case VpnProxyCategory.ProxyConfigured:
				list.Add(new NetworkFinding("proxy", FindingSeverity.Info, "Proxy set", finding.Detail + " VZN Booster does not change proxies.", suggestedFixIds));
				break;
			}
		}
		return list.OrderByDescending((NetworkFinding x) => x.Severity).ToList();
	}

	private static bool IsUsableIPv4(string address)
	{
		if (IPAddress.TryParse(address, out IPAddress address2) && address2.AddressFamily == AddressFamily.InterNetwork && !IPAddress.Any.Equals(address2))
		{
			return !IPAddress.IsLoopback(address2);
		}
		return false;
	}
}
