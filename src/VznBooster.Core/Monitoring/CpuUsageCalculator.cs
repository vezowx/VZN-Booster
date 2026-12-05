using System;

namespace VznBooster.Core.Monitoring;

public static class CpuUsageCalculator
{
	public static double? Calculate(CpuTimes previous, CpuTimes current)
	{
		ArgumentNullException.ThrowIfNull(previous, "previous");
		ArgumentNullException.ThrowIfNull(current, "current");
		if (current.Idle < previous.Idle || current.Kernel < previous.Kernel || current.User < previous.User)
		{
			return null;
		}
		ulong num = current.Idle - previous.Idle;
		ulong num2 = current.Kernel - previous.Kernel + (current.User - previous.User);
		if (num2 == 0L)
		{
			return null;
		}
		return Math.Clamp((double)(num2 - num) * 100.0 / (double)num2, 0.0, 100.0);
	}
}
