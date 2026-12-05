using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace VznBooster.Core.Privacy;

public static class DataMasker
{
	public const string Hidden = "[value hidden]";

	private const string Stars = "******";

	private const string Ipv6Mask = "****:****:****:****:****:****:****:****";

	private static readonly Regex UserFolder = new Regex("(?<=[\\\\/]Users[\\\\/])[^\\\\/]+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly HashSet<string> SharedProfiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Public", "Default", "Default User", "All Users" };

	public static string MaskIPv4(string? value)
	{
		if (!IPAddress.TryParse(value, out IPAddress address))
		{
			return "[value hidden]";
		}
		if (address.AddressFamily == AddressFamily.InterNetworkV6)
		{
			return "****:****:****:****:****:****:****:****";
		}
		byte[] addressBytes = address.GetAddressBytes();
		if (addressBytes[0] != 10)
		{
			if (addressBytes[0] == 172)
			{
				byte b = addressBytes[1];
				if (b >= 16 && b <= 31)
				{
					goto IL_0068;
				}
			}
			if (addressBytes[0] != 192 || addressBytes[1] != 168)
			{
				return "***.***.***.***";
			}
		}
		goto IL_0068;
		IL_0068:
		return $"{addressBytes[0]}.{addressBytes[1]}.***.***";
	}

	public static string MaskIPv6(string? value)
	{
		if (!IPAddress.TryParse(value, out IPAddress address) || address.AddressFamily != AddressFamily.InterNetworkV6)
		{
			return "[value hidden]";
		}
		return "****:****:****:****:****:****:****:****";
	}

	public static string MaskAddress(string? value)
	{
		if (!IPAddress.TryParse(value, out IPAddress address))
		{
			return "[value hidden]";
		}
		if (address.AddressFamily != AddressFamily.InterNetworkV6)
		{
			return MaskIPv4(value);
		}
		return "****:****:****:****:****:****:****:****";
	}

	public static string MaskMac(string? value)
	{
		if (new string((value ?? "").Where(Uri.IsHexDigit).ToArray()).Length != 12)
		{
			return "[value hidden]";
		}
		return "**:**:**:**:**:**";
	}

	public static string MaskName(string? value)
	{
		if (!string.IsNullOrEmpty(value))
		{
			return "******";
		}
		return string.Empty;
	}

	public static string MaskPath(string? path, string? userName = null)
	{
		if (string.IsNullOrEmpty(path))
		{
			return string.Empty;
		}
		string text = UserFolder.Replace(path, (Match m) => (!SharedProfiles.Contains(m.Value)) ? "******" : m.Value);
		if (!string.IsNullOrWhiteSpace(userName) && userName.Length >= 3)
		{
			text = text.Replace(userName, "******", StringComparison.OrdinalIgnoreCase);
		}
		return text;
	}

	public static string MaskText(string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return string.Empty;
		}
		if (value.Length > 2)
		{
			DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(0, 3);
			defaultInterpolatedStringHandler.AppendFormatted(value[0]);
			defaultInterpolatedStringHandler.AppendFormatted(new string('*', value.Length - 2));
			defaultInterpolatedStringHandler.AppendFormatted(value[value.Length - 1]);
			return defaultInterpolatedStringHandler.ToStringAndClear();
		}
		return new string('*', value.Length);
	}
}
