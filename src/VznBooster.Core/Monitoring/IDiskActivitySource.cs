using System;

namespace VznBooster.Core.Monitoring;

public interface IDiskActivitySource : IDisposable
{
	DiskActivitySnapshot? Read();
}
