using System.Collections.Generic;

namespace VznBooster.Core.Dns;

public static class DnsProfiles
{
	public static IReadOnlyList<DnsProfile> All { get; } = new DnsProfile[4]
	{
		new DnsProfile("cloudflare", "Cloudflare", "Padrão (sem filtro)", new string[2] { "1.1.1.1", "1.0.0.1" }, new string[2] { "2606:4700:4700::1111", "2606:4700:4700::1001" }, "https://developers.cloudflare.com/1.1.1.1/ip-addresses/", VerifiedAgainstOfficialSource: false),
		new DnsProfile("google", "Google Public DNS", "Padrão", new string[2] { "8.8.8.8", "8.8.4.4" }, new string[2] { "2001:4860:4860::8888", "2001:4860:4860::8844" }, "https://developers.google.com/speed/public-dns/docs/using", VerifiedAgainstOfficialSource: false),
		new DnsProfile("quad9", "Quad9", "Recomendado (bloqueio de malware, DNSSEC)", new string[2] { "9.9.9.9", "149.112.112.112" }, new string[2] { "2620:fe::fe", "2620:fe::9" }, "https://docs.quad9.net/services/", VerifiedAgainstOfficialSource: false),
		new DnsProfile("adguard", "AdGuard DNS", "Padrão (bloqueia anúncios e rastreadores)", new string[2] { "94.140.14.14", "94.140.15.15" }, new string[2] { "2a10:50c0::ad1:ff", "2a10:50c0::ad2:ff" }, "https://adguard-dns.io/en/public-dns.html", VerifiedAgainstOfficialSource: false)
	};

}
