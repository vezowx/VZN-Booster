using System;
using System.IO;
using System.Security;
using VznBooster.Core.Tweaker;

namespace VznBooster.Core.Networking;

public static class ProxyReader
{
	private const string Key = "Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings";

	public static ProxySettings Read(IRegistryAccessor registry)
	{
		ArgumentNullException.ThrowIfNull(registry, "registry");
		try
		{
			ValueSnapshot valueSnapshot = registry.Read("Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings", "ProxyEnable");
			ValueSnapshot valueSnapshot2 = registry.Read("Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings", "ProxyServer");
			ValueSnapshot valueSnapshot3 = registry.Read("Software\\Microsoft\\Windows\\CurrentVersion\\Internet Settings", "AutoConfigURL");
			bool flag = valueSnapshot.Exists && valueSnapshot.Kind == RegKind.DWord && valueSnapshot.Value == "1";
			return new ProxySettings(Readable: true, flag, (flag && valueSnapshot2.Exists) ? valueSnapshot2.Value : null, valueSnapshot3.Exists ? valueSnapshot3.Value : null);
		}
		catch (Exception ex) when (((ex is NotSupportedException || ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) ? 1 : 0) != 0)
		{
			return new ProxySettings(Readable: false, Enabled: false, null, null);
		}
	}
}
