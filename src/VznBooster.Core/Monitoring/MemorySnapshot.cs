namespace VznBooster.Core.Monitoring;

public sealed record MemorySnapshot(long TotalBytes, long AvailableBytes, long? CommitLimitBytes = null, long? CommitAvailableBytes = null)
{
	public long? CommitUsedBytes
	{
		get
		{
			long? commitLimitBytes = CommitLimitBytes;
			if (commitLimitBytes.HasValue)
			{
				long valueOrDefault = commitLimitBytes.GetValueOrDefault();
				commitLimitBytes = CommitAvailableBytes;
				if (commitLimitBytes.HasValue)
				{
					long valueOrDefault2 = commitLimitBytes.GetValueOrDefault();
					return valueOrDefault - valueOrDefault2;
				}
			}
			return null;
		}
	}

	public long UsedBytes => TotalBytes - AvailableBytes;

	public double UsedPercent
	{
		get
		{
			if (TotalBytes <= 0)
			{
				return 0.0;
			}
			return (double)UsedBytes * 100.0 / (double)TotalBytes;
		}
	}
}
