namespace VznBooster.Core.Dns;

/// <summary>A public DNS resolver the user can apply to one adapter.</summary>
/// <param name="FiltersDomains">True when the resolver blocks some domains (malware, ads). The UI warns about it.</param>
/// <param name="VerifiedAgainstOfficialSource">True when the addresses were checked against <paramref name="DocumentationUrl"/>.</param>
public sealed record DnsProfile(
	string Id,
	string Name,
	string Variant,
	IReadOnlyList<string> IPv4,
	IReadOnlyList<string> IPv6,
	string DocumentationUrl,
	bool VerifiedAgainstOfficialSource,
	bool FiltersDomains = false);
