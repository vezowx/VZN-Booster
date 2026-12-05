using System;

namespace VznBooster.Core.Networking;

public static class SpeedTestCalculator
{
	public static double MegabitsPerSecond(long bytes, TimeSpan elapsed)
	{
		if (bytes < 0)
		{
			throw new ArgumentOutOfRangeException("bytes");
		}
		if (elapsed <= TimeSpan.Zero)
		{
			throw new ArgumentOutOfRangeException("elapsed");
		}
		return (double)bytes * 8.0 / elapsed.TotalSeconds / 1000000.0;
	}
}
