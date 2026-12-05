using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace VznBooster.Core.Dns;

public static class DnsProfileMatcher
{
	public static DnsProfile? Identify(IEnumerable<string> addresses)
	{
		ArgumentNullException.ThrowIfNull(addresses, "addresses");
		List<string> list = new List<string>();
		foreach (string address2 in addresses)
		{
			if (!IPAddress.TryParse(address2, out IPAddress address))
			{
				return null;
			}
			list.Add(address.ToString());
		}
		if (list.Count == 0)
		{
			return null;
		}
		foreach (DnsProfile item in DnsProfiles.All)
		{
			HashSet<string> hashSet = (from x in item.IPv4.Concat(item.IPv6)
				select IPAddress.Parse(x).ToString()).ToHashSet();
			if (list.All(hashSet.Contains))
			{
				return item;
			}
		}
		return null;
	}
}
