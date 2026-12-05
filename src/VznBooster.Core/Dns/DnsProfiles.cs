namespace VznBooster.Core.Dns;

/// <summary>
/// Built-in DNS profiles. Addresses were checked against each provider's documentation on 2026-12-05.
/// Re-check the linked page before changing an address.
/// </summary>
public static class DnsProfiles
{
	public static IReadOnlyList<DnsProfile> All { get; } =
	[
		new("cloudflare", "Cloudflare", "1.1.1.1, no filtering",
			["1.1.1.1", "1.0.0.1"], ["2606:4700:4700::1111", "2606:4700:4700::1001"],
			"https://developers.cloudflare.com/1.1.1.1/ip-addresses/", VerifiedAgainstOfficialSource: true),
		new("google", "Google Public DNS", "No filtering",
			["8.8.8.8", "8.8.4.4"], ["2001:4860:4860::8888", "2001:4860:4860::8844"],
			"https://developers.google.com/speed/public-dns/docs/using", VerifiedAgainstOfficialSource: true),
		new("quad9", "Quad9", "Secure: blocks malware domains, DNSSEC",
			["9.9.9.9", "149.112.112.112"], ["2620:fe::fe", "2620:fe::9"],
			"https://docs.quad9.net/services/", VerifiedAgainstOfficialSource: true, FiltersDomains: true),
		new("controld", "Control D", "Free unfiltered resolver",
			["76.76.2.0", "76.76.10.0"], ["2606:1a40::", "2606:1a40:1::"],
			"https://docs.controld.com/docs/free-dns", VerifiedAgainstOfficialSource: true),
		new("controld-malware", "Control D", "Free resolver that blocks malware",
			["76.76.2.1", "76.76.10.1"], ["2606:1a40::1", "2606:1a40:1::1"],
			"https://docs.controld.com/docs/free-dns", VerifiedAgainstOfficialSource: true, FiltersDomains: true),
		new("adguard", "AdGuard DNS", "Default: blocks ads and trackers",
			["94.140.14.14", "94.140.15.15"], ["2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff"],
			"https://adguard-dns.io/en/public-dns.html", VerifiedAgainstOfficialSource: true, FiltersDomains: true),
	];
}
