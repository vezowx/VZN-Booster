using System.Collections.Generic;

namespace VznBooster.Core.Hardware;

public interface IDisplayModeSource
{
	IReadOnlyList<DisplayModeInfo> Read();
}
