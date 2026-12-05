using System.Collections.Generic;

namespace VznBooster.Core.Networking;

public sealed record NetworkAdapterInfo(string Id, string Name, string Description, string Type, string Status, double? LinkSpeedMbps, IReadOnlyList<string> DnsServers, IReadOnlyList<string> Gateways, int? InterfaceIndex, DnsConfigSource DnsSource, IReadOnlyList<string> StaticDnsServers, string? MacAddress = null, IReadOnlyList<string>? IpAddresses = null);
