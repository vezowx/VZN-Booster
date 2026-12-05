using System;

namespace VznBooster.Core.Hardware;

public interface ISensorReader : IDisposable
{
	bool IsAvailable { get; }

	SensorSnapshot Read();
}
