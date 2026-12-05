using System.Collections.Generic;
using VznBooster.Core.Networking;

namespace VznBooster.Core.Dns;

public sealed record DnsApplyPlan(NetworkAdapterInfo Adapter, DnsProfile Profile, IReadOnlyList<string> NewServers, string CurrentDescription, IReadOnlyList<string> Warnings);
