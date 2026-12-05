using System.Collections.Generic;

namespace VznBooster.Core.Monitoring;

public interface ISystemSampler
{
	CpuTimes? ReadCpuTimes();

	MemorySnapshot? ReadMemory();

	IReadOnlyList<DriveSnapshot> ReadDrives();

	IReadOnlyList<CpuTimes> ReadPerCoreCpuTimes();

	IReadOnlyList<ProcessorFrequency>? ReadProcessorFrequencies();
}
