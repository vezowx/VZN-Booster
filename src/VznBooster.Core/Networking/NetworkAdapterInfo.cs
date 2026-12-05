namespace VznBooster.Core.Networking;

/// <param name="IPv4DhcpEnabled">True when IPv4 gets its address from DHCP, false for a static address, null when unknown.</param>
public sealed record NetworkAdapterInfo(
	string Id,
	string Name,
	string Description,
	string Type,
	string Status,
	double? LinkSpeedMbps,
	IReadOnlyList<string> DnsServers,
	IReadOnlyList<string> Gateways,
	int? InterfaceIndex,
	DnsConfigSource DnsSource,
	IReadOnlyList<string> StaticDnsServers,
	string? MacAddress = null,
	IReadOnlyList<string>? IpAddresses = null,
	bool? IPv4DhcpEnabled = null);
