using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Networking;

public sealed record VpnProxyReport(IReadOnlyList<VpnProxyFinding> Findings)
{
	public bool VpnLikely => Findings.Any((VpnProxyFinding f) => f.Category == VpnProxyCategory.VpnConnectedLikely);
}
