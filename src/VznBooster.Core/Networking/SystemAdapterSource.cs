using System.Collections.Generic;

namespace VznBooster.Core.Networking;

public sealed class SystemAdapterSource : IAdapterSource
{
	public IReadOnlyList<NetworkAdapterInfo> ReadAll()
	{
		return NetworkAdapterReader.ReadAll();
	}
}
