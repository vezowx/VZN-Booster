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
			List<string> list2 = new List<string>();
			List<string> list3 = new List<string>();
			List<string> list4 = new List<string>();
			int? interfaceIndex = null;
			try
			{
				IPInterfaceProperties iPProperties = networkInterface.GetIPProperties();
				list2.AddRange(iPProperties.DnsAddresses.Select((IPAddress a) => a.ToString()));
				list3.AddRange(iPProperties.GatewayAddresses.Select((GatewayIPAddressInformation g) => g.Address.ToString()));
				list4.AddRange(iPProperties.UnicastAddresses.Select((UnicastIPAddressInformation a) => a.Address.ToString()));
				interfaceIndex = iPProperties.GetIPv4Properties().Index;
			}
			catch (NetworkInformationException)
			{
			}
			(DnsConfigSource Source, IReadOnlyList<string> Servers) tuple = DnsConfigReader.Read(networkInterface.Id);
			DnsConfigSource item = tuple.Source;
			IReadOnlyList<string> item2 = tuple.Servers;
			PhysicalAddress physicalAddress = networkInterface.GetPhysicalAddress();
			object obj;
			if (physicalAddress != null)
			{
				byte[] addressBytes = physicalAddress.GetAddressBytes();
				if (addressBytes != null && addressBytes.Length > 0)
				{
					obj = string.Join(':', addressBytes.Select((byte b) => b.ToString("X2")));
					goto IL_0161;
				}
			}
			obj = null;
			goto IL_0161;
			IL_0161:
			string macAddress = (string)obj;
			double? linkSpeedMbps = ((networkInterface.Speed > 0) ? new double?((double)networkInterface.Speed / 1000000.0) : null);
			list.Add(new NetworkAdapterInfo(networkInterface.Id, networkInterface.Name, networkInterface.Description, networkInterface.NetworkInterfaceType.ToString(), networkInterface.OperationalStatus.ToString(), linkSpeedMbps, list2, list3, interfaceIndex, item, item2, macAddress, list4));
		}
		return list;
	}
}
