using System;
using System.Collections.Generic;
using VznBooster.Core.Networking;

namespace VznBooster.Core.Dns;

public sealed record DnsComparison(IReadOnlyList<DnsProviderResult> Results, string? BestId, string Verdict, MeasurementKind Kind, DateTimeOffset StartedUtc);
