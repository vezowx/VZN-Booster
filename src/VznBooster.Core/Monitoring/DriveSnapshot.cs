namespace VznBooster.Core.Monitoring;

public sealed record DriveSnapshot(string Name, long TotalBytes, long FreeBytes)
{
	public double FreePercent
	{
		get
		{
			if (TotalBytes <= 0)
			{
				return 0.0;
			}
			return (double)FreeBytes * 100.0 / (double)TotalBytes;
		}
	}

	public double UsedPercent
	{
		get
		{
			if (TotalBytes <= 0)
			{
				return 0.0;
			}
			return (double)(TotalBytes - FreeBytes) * 100.0 / (double)TotalBytes;
		}
	}
}
