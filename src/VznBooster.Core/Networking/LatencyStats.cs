using System;
using System.Collections.Generic;
using System.Linq;

namespace VznBooster.Core.Networking;

public sealed record LatencyStats(int Sent, int Received, double? MinMs, double? AvgMs, double? MaxMs, double? StdDevMs, double? JitterMs, double LossPercent)
{
	public static LatencyStats FromSamples(IReadOnlyList<double?> samples)
	{
		ArgumentNullException.ThrowIfNull(samples, "samples");
		if (samples.Count == 0)
		{
			throw new ArgumentException("É necessário ao menos uma amostra.", "samples");
		}
		List<double> list = new List<double>();
		foreach (double? sample in samples)
		{
			if (sample.HasValue)
			{
				if (double.IsNaN(sample.Value) || double.IsInfinity(sample.Value) || sample.Value < 0.0)
				{
					throw new ArgumentException("Amostra de latência inválida.", "samples");
				}
				list.Add(sample.Value);
			}
		}
		int count = samples.Count;
		double lossPercent = (double)(count - list.Count) * 100.0 / (double)count;
		if (list.Count == 0)
		{
			return new LatencyStats(count, 0, null, null, null, null, null, lossPercent);
		}
		double avg = list.Average();
		double value = Math.Sqrt(list.Sum((double r) => (r - avg) * (r - avg)) / (double)list.Count);
		double? jitterMs = null;
		if (list.Count >= 2)
		{
			double num = 0.0;
			for (int i = 1; i < list.Count; i++)
			{
				num += Math.Abs(list[i] - list[i - 1]);
			}
			jitterMs = num / (double)(list.Count - 1);
		}
		return new LatencyStats(count, list.Count, list.Min(), avg, list.Max(), value, jitterMs, lossPercent);
	}
}
