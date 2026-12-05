using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace VznBooster.Core.Networking;

public static class DnsConfigReader
{
	private static readonly Regex GuidPattern = new Regex("^\\{[0-9A-Fa-f\\-]{36}\\}$", RegexOptions.Compiled);

	public static (DnsConfigSource Source, IReadOnlyList<string> Servers) Read(string adapterId)
	{
		string[] item = Array.Empty<string>();
		if (!OperatingSystem.IsWindows())
		{
			return (Source: DnsConfigSource.Unknown, Servers: item);
		}
		if (adapterId == null || !GuidPattern.IsMatch(adapterId))
		{
			return (Source: DnsConfigSource.Unknown, Servers: item);
		}
		try
		{
			using RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\" + adapterId);
			if (registryKey == null)
			{
				return (Source: DnsConfigSource.Unknown, Servers: item);
			}
			string text = registryKey.GetValue("NameServer") as string;
			if (string.IsNullOrWhiteSpace(text))
			{
				return (Source: DnsConfigSource.Automatic, Servers: item);
			}
			List<string> list = new List<string>();
			string[] array = text.Split(new char[3] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < array.Length; i++)
			{
				if (IPAddress.TryParse(array[i], out IPAddress address) && address.AddressFamily == AddressFamily.InterNetwork)
				{
					list.Add(address.ToString());
				}
			}
			return (list.Count > 0) ? (Source: DnsConfigSource.Static, Servers: (IReadOnlyList<string>)list) : (Source: DnsConfigSource.Unknown, Servers: (IReadOnlyList<string>)item);
		}
		catch (Exception ex) when (((ex is SecurityException || ex is UnauthorizedAccessException || ex is IOException) ? 1 : 0) != 0)
		{
			return (Source: DnsConfigSource.Unknown, Servers: item);
		}
	}
}
