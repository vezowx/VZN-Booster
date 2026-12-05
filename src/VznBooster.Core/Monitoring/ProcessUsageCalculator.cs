using System;
using System.Collections.Generic;

namespace VznBooster.Core.Monitoring;

public static class ProcessUsageCalculator
{
	public static IReadOnlyDictionary<int, double> ComputeCpu(IReadOnlyDictionary<int, TimeSpan> previous, IReadOnlyList<ProcessSnapshot> current, TimeSpan elapsed, int logicalProcessors)
	{
		ArgumentNullException.ThrowIfNull(previous, "previous");
		ArgumentNullException.ThrowIfNull(current, "current");
		Dictionary<int, double> dictionary = new Dictionary<int, double>();
		if (elapsed <= TimeSpan.Zero || logicalProcessors <= 0)
		{
			return dictionary;
		}
		foreach (ProcessSnapshot item in current)
		{
			TimeSpan? cpuTime = item.CpuTime;
			if (!cpuTime.HasValue)
			{
				continue;
			}
			TimeSpan valueOrDefault = cpuTime.GetValueOrDefault();
			if (previous.TryGetValue(item.Pid, out var value))
			{
				TimeSpan timeSpan = valueOrDefault - value;
				if (!(timeSpan < TimeSpan.Zero))
				{
					dictionary[item.Pid] = Math.Clamp(timeSpan.TotalSeconds / (elapsed.TotalSeconds * (double)logicalProcessors) * 100.0, 0.0, 100.0);
				}
			}
		}
		return dictionary;
	}
}
