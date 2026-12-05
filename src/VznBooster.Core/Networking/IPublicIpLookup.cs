using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public interface IPublicIpLookup
{
	Task<PublicIpInfo?> LookupAsync(CancellationToken ct = default(CancellationToken));
}
