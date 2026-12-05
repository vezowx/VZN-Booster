namespace VznBooster.Core.Monitoring;

public sealed record MemoryOptimizationResult(int TrimmedProcesses, int SkippedProcesses, long? AvailableBeforeBytes, long? AvailableAfterBytes)
{
	public long? AvailableDeltaBytes
	{
		get
		{
			long? availableBeforeBytes = AvailableBeforeBytes;
			if (availableBeforeBytes.HasValue)
			{
				long valueOrDefault = availableBeforeBytes.GetValueOrDefault();
				availableBeforeBytes = AvailableAfterBytes;
				if (availableBeforeBytes.HasValue)
				{
					long valueOrDefault2 = availableBeforeBytes.GetValueOrDefault();
					return valueOrDefault2 - valueOrDefault;
				}
			}
			return null;
		}
	}
}
