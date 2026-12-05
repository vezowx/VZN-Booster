using System.Collections.Generic;

namespace VznBooster.Core.Networking;

public interface IAdapterSource
{
	IReadOnlyList<NetworkAdapterInfo> ReadAll();
}
