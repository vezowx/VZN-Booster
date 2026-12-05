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
			list.Add(new NetworkFinding("no-gateway", FindingSeverity.Problem, "Sem conexão com um gateway IPv4", "Nenhum adaptador ativo com gateway IPv4 foi encontrado. Verifique cabo, Wi-Fi e o roteador; nenhuma correção automática é indicada.", suggestedFixIds));
		}
		LatencyStats gateway = s.Gateway;
		if ((object)gateway != null)
		{
			if (gateway.Received == 0)
			{
				list.Add(new NetworkFinding("gateway-silent", FindingSeverity.Warning, "O gateway não respondeu ao ping", $"{gateway.Sent} tentativas sem resposta. Alguns roteadores bloqueiam ICMP; isso sozinho não prova falta de conectividade.", suggestedFixIds));
			}
			else
			{
				if (gateway.LossPercent >= 5.0)
				{
					list.Add(new NetworkFinding("gateway-loss", FindingSeverity.Problem, "Perda de pacotes até o gateway", $"{gateway.LossPercent:0.#}% de perda ({gateway.Received}/{gateway.Sent} respostas). Causa provável local: Wi-Fi, cabo ou roteador.", suggestedFixIds));
				}
				else if (gateway.LossPercent > 0.0)
				{
					list.Add(new NetworkFinding("gateway-loss-minor", FindingSeverity.Warning, "Perda ocasional de pacotes até o gateway", $"{gateway.LossPercent:0.#}% de perda ({gateway.Received}/{gateway.Sent} respostas). Uma medição curta não é conclusiva.", suggestedFixIds));
				}
				double? avgMs = gateway.AvgMs;
				if (avgMs.HasValue)
				{
					double valueOrDefault = avgMs.GetValueOrDefault();
					if (valueOrDefault > 30.0)
					{
						list.Add(new NetworkFinding("gateway-latency", FindingSeverity.Warning, "Latência alta até o gateway", $"Média de {valueOrDefault:0.0} ms até o roteador (em rede local costuma ser bem menor). Em Wi-Fi, sinal fraco ou congestionamento podem explicar.", suggestedFixIds));
					}
				}
				avgMs = gateway.JitterMs;
				if (avgMs.HasValue)
				{
					double valueOrDefault2 = avgMs.GetValueOrDefault();
					if (valueOrDefault2 > 15.0)
					{
						list.Add(new NetworkFinding("gateway-jitter", FindingSeverity.Warning, "Variação alta de latência (jitter) até o gateway", $"Jitter de {valueOrDefault2:0.0} ms. Pode indicar interferência no Wi-Fi ou rede local ocupada.", suggestedFixIds));
					}
				}
			}
		}
		LatencyStats dns = s.Dns;
		if ((object)dns != null)
		{
			if (dns.Received == 0)
			{
				list.Add(new NetworkFinding("dns-fail", FindingSeverity.Problem, "O servidor DNS configurado não respondeu", $"{dns.Sent} consultas sem resposta. Se a conexão com o gateway está boa, limpar o cache DNS pode ajudar; renovar o DHCP é o passo seguinte.", new string[2] { "net.dns-flush", "net.dhcp-renew" }));
			}
			else if (dns.Received < dns.Sent)
			{
				list.Add(new NetworkFinding("dns-partial", FindingSeverity.Warning, "O servidor DNS perdeu consultas", $"{dns.Received}/{dns.Sent} respostas.", new string[1] { "net.dns-flush" }));
			}
			else
			{
				double? avgMs = dns.AvgMs;
				if (avgMs.HasValue)
				{
					double valueOrDefault3 = avgMs.GetValueOrDefault();
					if (valueOrDefault3 > 100.0)
					{
						list.Add(new NetworkFinding("dns-slow", FindingSeverity.Warning, "Servidor DNS lento", $"Média de {valueOrDefault3:0.0} ms por consulta. Use \"Comparar DNS\" para ver se outro servidor responde melhor; isso afeta a resolução de nomes, não o ping da partida.", suggestedFixIds));
					}
				}
			}
		}
		else if (s.HasGateway && !s.DnsServerFound)
		{
			list.Add(new NetworkFinding("dns-none", FindingSeverity.Info, "Nenhum servidor DNS IPv4 encontrado no adaptador ativo", "O teste de DNS não foi executado.", suggestedFixIds));
		}
		foreach (VpnProxyFinding finding in s.VpnProxy.Findings)
		{
			switch (finding.Category)
			{
			case VpnProxyCategory.VpnConnectedLikely:
			case VpnProxyCategory.VpnPossibleUnconfirmed:
				list.Add(new NetworkFinding("vpn", FindingSeverity.Info, "Indício de VPN", finding.Detail + " Resultados de latência refletem o caminho pela VPN.", suggestedFixIds));
				break;
			case VpnProxyCategory.ProxyConfigured:
				list.Add(new NetworkFinding("proxy", FindingSeverity.Info, "Proxy configurado", finding.Detail + " O VZN Booster não altera proxies.", suggestedFixIds));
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
