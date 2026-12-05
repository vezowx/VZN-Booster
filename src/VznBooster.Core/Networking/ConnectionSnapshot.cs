using System;

namespace VznBooster.Core.Networking;

public sealed record ConnectionSnapshot(DateTimeOffset CapturedUtc, bool HasGateway, LatencyStats? Gateway, LatencyStats? Dns, bool DnsServerFound, ProxySettings Proxy, VpnProxyReport VpnProxy);
