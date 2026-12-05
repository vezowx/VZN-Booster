using System;
using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Networking;

public static class VpnProxyDetector
{
	private static readonly string[] VpnKeywords = new string[23]
	{
		"wireguard", "wintun", "nordlynx", "openvpn", "tap-windows", "tap-win", "ovpn", "vpn", "anyconnect", "forticlient",
		"fortinet", "globalprotect", "pangp", "tailscale", "zerotier", "protonvpn", "mullvad", "expressvpn", "surfshark", "cloudflare warp",
		"warp", "hamachi", "softether"
	};

	private static readonly string[] MiniportKeywords = new string[4] { "miniport (pptp)", "miniport (l2tp)", "miniport (sstp)", "miniport (ikev2)" };

	private static readonly string[] NotVpn = new string[4] { "teredo", "isatap", "6to4", "ip-https" };

	public static VpnProxyReport Evaluate(IReadOnlyList<NetworkAdapterInfo> adapters, ProxySettings proxy)
	{
		ArgumentNullException.ThrowIfNull(adapters, "adapters");
		ArgumentNullException.ThrowIfNull(proxy, "proxy");
		List<VpnProxyFinding> list = new List<VpnProxyFinding>();
		foreach (NetworkAdapterInfo adapter in adapters)
		{
			string @object = (adapter.Name + " " + adapter.Description).ToLowerInvariant();
			if (NotVpn.Any(@object.Contains))
			{
				continue;
			}
			bool flag = string.Equals(adapter.Status, "Up", StringComparison.OrdinalIgnoreCase);
			if (MiniportKeywords.Any(@object.Contains))
			{
				if (flag)
				{
					list.Add(new VpnProxyFinding(VpnProxyCategory.VpnConnectedLikely, "Adaptador de VPN do Windows ativo: " + adapter.Name + ". Indício de conexão; não confirma que o tráfego passa pela VPN."));
				}
				continue;
			}
			if (VpnKeywords.Any(@object.Contains))
			{
				list.Add(flag ? new VpnProxyFinding(VpnProxyCategory.VpnConnectedLikely, "Adaptador de VPN ativo: " + adapter.Name + ". Indício de conexão; não confirma que o tráfego passa pela VPN.") : new VpnProxyFinding(VpnProxyCategory.VpnPossibleUnconfirmed, "Adaptador associado a VPN encontrado, mas não ativo: " + adapter.Name + ". A conexão não está confirmada."));
				continue;
			}
			bool flag2 = flag;
			if (flag2)
			{
				string type = adapter.Type;
				bool flag3 = ((type == "Tunnel" || type == "Ppp") ? true : false);
				flag2 = flag3;
			}
			if (flag2)
			{
				list.Add(new VpnProxyFinding(VpnProxyCategory.VpnPossibleUnconfirmed, $"Adaptador de túnel ativo ({adapter.Type}): {adapter.Name}. Pode ser uma VPN, mas isso não está confirmado."));
			}
		}
		if (proxy.Enabled)
		{
			list.Add(new VpnProxyFinding(VpnProxyCategory.ProxyConfigured, "Proxy configurado no Windows (servidor: " + (proxy.Server ?? "não informado") + ")."));
		}
		if (!string.IsNullOrWhiteSpace(proxy.AutoConfigUrl))
		{
			list.Add(new VpnProxyFinding(VpnProxyCategory.ProxyConfigured, "Script de configuração automática de proxy (PAC) definido: " + proxy.AutoConfigUrl));
		}
		if (list.Count == 0)
		{
			list.Add(proxy.Readable ? new VpnProxyFinding(VpnProxyCategory.NoEvidence, "Nenhum indício de VPN ou proxy encontrado nos adaptadores e nas configurações lidas.") : new VpnProxyFinding(VpnProxyCategory.Inconclusive, "Estado inconclusivo: não foi possível ler as configurações de proxy do Windows, e nenhum adaptador de VPN foi identificado."));
		}
		return new VpnProxyReport(list);
	}
}
