using System.Collections.Generic;

namespace VznBooster.Core.Dns;

public sealed record DnsProfile(string Id, string Name, string Variant, IReadOnlyList<string> IPv4, IReadOnlyList<string> IPv6, string DocumentationUrl, bool VerifiedAgainstOfficialSource);
