using System;

namespace VznBooster.Core.Networking;

public sealed record PublicIpInfo(string Ip, string? Provider, DateTimeOffset FetchedAt);
