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
					list.Add(new VpnProxyFinding(VpnProxyCategory.VpnConnectedLikely, "Windows VPN adapter active: " + adapter.Name + ". This signals a connection. It does not confirm that traffic goes through the VPN."));
				}
				continue;
			}
			if (VpnKeywords.Any(@object.Contains))
			{
				list.Add(flag ? new VpnProxyFinding(VpnProxyCategory.VpnConnectedLikely, "VPN adapter active: " + adapter.Name + ". This signals a connection. It does not confirm that traffic goes through the VPN.") : new VpnProxyFinding(VpnProxyCategory.VpnPossibleUnconfirmed, "VPN-related adapter found, but not active: " + adapter.Name + ". The connection is not confirmed."));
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
				list.Add(new VpnProxyFinding(VpnProxyCategory.VpnPossibleUnconfirmed, $"Tunnel adapter active ({adapter.Type}): {adapter.Name}. It can be a VPN, but this is not confirmed."));
			}
		}
		if (proxy.Enabled)
		{
			list.Add(new VpnProxyFinding(VpnProxyCategory.ProxyConfigured, "Proxy set in Windows (server: " + (proxy.Server ?? "not reported") + ")."));
		}
		if (!string.IsNullOrWhiteSpace(proxy.AutoConfigUrl))
		{
			list.Add(new VpnProxyFinding(VpnProxyCategory.ProxyConfigured, "Proxy auto-configuration script (PAC) set: " + proxy.AutoConfigUrl));
		}
		if (list.Count == 0)
		{
			list.Add(proxy.Readable ? new VpnProxyFinding(VpnProxyCategory.NoEvidence, "No sign of a VPN or proxy in the adapters and settings read.") : new VpnProxyFinding(VpnProxyCategory.Inconclusive, "Inconclusive: the Windows proxy settings could not be read, and no VPN adapter was identified."));
		}
		return new VpnProxyReport(list);
	}
}
