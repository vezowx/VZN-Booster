using System.Collections.Generic;

namespace VznBooster.Core.Monitoring;

public interface IProcessSampler
{
	IReadOnlyList<ProcessSnapshot> Sample();
}
