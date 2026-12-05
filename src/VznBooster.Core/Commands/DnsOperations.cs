using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace VznBooster.Core.Commands;

public static class DnsOperations
{
	private const string PowerShell = "WindowsPowerShell\\v1.0\\powershell.exe";

	public static ValidatedOperation Set(int interfaceIndex, IReadOnlyList<string> ipv4Servers)
	{
		CheckIndex(interfaceIndex);
		ArgumentNullException.ThrowIfNull(ipv4Servers, "ipv4Servers");
		if (ipv4Servers.Count < 1 || ipv4Servers.Count > 4)
		{
			throw new ArgumentException("Enter 1 to 4 DNS servers.", "ipv4Servers");
		}
		List<string> list = new List<string>();
		foreach (string ipv4Server in ipv4Servers)
		{
			if (!IPAddress.TryParse(ipv4Server, out IPAddress address) || address.AddressFamily != AddressFamily.InterNetwork)
			{
				throw new ArgumentException("Invalid IPv4 DNS address.", "ipv4Servers");
			}
			list.Add(address.ToString());
		}
		string value = string.Join(",", list.Select((string c) => "'" + c + "'"));
		string command = $"Set-DnsClientServerAddress -InterfaceIndex {interfaceIndex} -ServerAddresses ({value}) -ErrorAction Stop";
		return Build("dns.set", "Sets the adapter's IPv4 DNS servers.", command, "Changes the IPv4 DNS of the selected adapter. Requires administrator. Reversible from Restore.");
	}

	public static ValidatedOperation Reset(int interfaceIndex)
	{
		CheckIndex(interfaceIndex);
		string command = $"Set-DnsClientServerAddress -InterfaceIndex {interfaceIndex} -ResetServerAddresses -ErrorAction Stop";
		return Build("dns.reset", "Returns the adapter's DNS to automatic (DHCP).", command, "Returns the adapter's DNS to automatic mode. Requires administrator.");
	}

	private static void CheckIndex(int i)
	{
		if (i <= 0)
		{
			throw new ArgumentOutOfRangeException("i", "Invalid interface index.");
		}
	}

	private static ValidatedOperation Build(string id, string description, string command, string warning)
	{
		return new ValidatedOperation(new AllowedOperation(id, "DNS", description, "WindowsPowerShell\\v1.0\\powershell.exe", new string[4] { "-NoProfile", "-NonInteractive", "-Command", command }, RiskLevel.ReversibleChange, RequiresAdmin: true, RequiresRestart: false, warning, TimeSpan.FromSeconds(30.0)));
	}
}
