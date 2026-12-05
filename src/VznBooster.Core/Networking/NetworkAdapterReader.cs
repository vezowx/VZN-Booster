using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;

namespace VznBooster.Core.Networking;

public static class NetworkAdapterReader
{
	public static IReadOnlyList<NetworkAdapterInfo> ReadAll()
	{
		List<NetworkAdapterInfo> list = new List<NetworkAdapterInfo>();
		NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
		foreach (NetworkInterface networkInterface in allNetworkInterfaces)
		{
			if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
			{
				continue;
			}
			var dns = new List<string>();
			var gateways = new List<string>();
			var addresses = new List<string>();
			int? interfaceIndex = null;
			bool? dhcpEnabled = null;
			try
			{
				IPInterfaceProperties props = networkInterface.GetIPProperties();
				dns.AddRange(props.DnsAddresses.Select(a => a.ToString()));
				gateways.AddRange(props.GatewayAddresses.Select(g => g.Address.ToString()));
				addresses.AddRange(props.UnicastAddresses.Select(a => a.Address.ToString()));
				IPv4InterfaceProperties v4 = props.GetIPv4Properties();
				interfaceIndex = v4.Index;
				dhcpEnabled = v4.IsDhcpEnabled;
			}
			catch (NetworkInformationException)
			{
				// IPv4 is not enabled on this adapter. The other fields stay as read.
			}
			var (dnsSource, staticDns) = DnsConfigReader.Read(networkInterface.Id);
			byte[]? mac = networkInterface.GetPhysicalAddress()?.GetAddressBytes();
			string? macAddress = mac is { Length: > 0 } ? string.Join(':', mac.Select(b => b.ToString("X2"))) : null;
			double? linkSpeedMbps = networkInterface.Speed > 0 ? networkInterface.Speed / 1_000_000.0 : null;
			list.Add(new NetworkAdapterInfo(networkInterface.Id, networkInterface.Name, networkInterface.Description,
				networkInterface.NetworkInterfaceType.ToString(), networkInterface.OperationalStatus.ToString(), linkSpeedMbps,
				dns, gateways, interfaceIndex, dnsSource, staticDns, macAddress, addresses, dhcpEnabled));
		}
		return list;
	}
}
