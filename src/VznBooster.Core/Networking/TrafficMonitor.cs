using System;

namespace VznBooster.Core.Networking;

public sealed class TrafficMonitor
{
	private readonly ITrafficSource _source;

	private readonly Func<DateTimeOffset> _now;

	private (long Sent, long Received)? _previous;

	private DateTimeOffset _previousAt;

	public TrafficMonitor(ITrafficSource source, Func<DateTimeOffset>? now = null)
	{
		_source = source ?? throw new ArgumentNullException("source");
		_now = now ?? ((Func<DateTimeOffset>)(() => DateTimeOffset.UtcNow));
	}

	public TrafficSnapshot Sample()
	{
		(long Sent, long Received) tuple = _source.ReadTotals();
		long item = tuple.Sent;
		long item2 = tuple.Received;
		DateTimeOffset dateTimeOffset = _now();
		double? sendBytesPerSecond = null;
		double? receiveBytesPerSecond = null;
		(long, long)? previous = _previous;
		if (previous.HasValue)
		{
			(long, long) valueOrDefault = previous.GetValueOrDefault();
			double totalSeconds = (dateTimeOffset - _previousAt).TotalSeconds;
			if (totalSeconds >= 0.25 && item >= valueOrDefault.Item1 && item2 >= valueOrDefault.Item2)
			{
				sendBytesPerSecond = (double)(item - valueOrDefault.Item1) / totalSeconds;
				receiveBytesPerSecond = (double)(item2 - valueOrDefault.Item2) / totalSeconds;
			}
		}
		_previous = (item, item2);
		_previousAt = dateTimeOffset;
		return new TrafficSnapshot(item, item2, sendBytesPerSecond, receiveBytesPerSecond, _source.CountTcpEstablished(), _source.CountTcpListening());
	}
}
