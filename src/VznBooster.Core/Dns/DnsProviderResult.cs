using VznBooster.Core.Networking;

namespace VznBooster.Core.Dns;

public sealed record DnsProviderResult(DnsCandidate Candidate, LatencyStats Stats, int Failures, int Queries);
