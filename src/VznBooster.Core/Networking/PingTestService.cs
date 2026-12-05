using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public sealed class PingTestService
{
	public const int MaxSamples = 100;

	private static readonly TimeSpan MaxInterval = TimeSpan.FromSeconds(5.0);

	private static readonly TimeSpan MinTimeout = TimeSpan.FromMilliseconds(100.0);

	private static readonly TimeSpan MaxTimeout = TimeSpan.FromSeconds(10.0);

	private readonly IPingProbe _probe;

	public PingTestService(IPingProbe probe)
	{
		_probe = probe ?? throw new ArgumentNullException("probe");
	}

	public async Task<PingTestResult> RunAsync(string target, int samples, TimeSpan interval, TimeSpan timeout, CancellationToken ct = default(CancellationToken))
	{
		target = (target ?? string.Empty).Trim();
		if (Uri.CheckHostName(target) == UriHostNameType.Unknown)
		{
			throw new ArgumentException("Invalid target: enter a host name or IP address.", "target");
		}
		if (samples < 1 || samples > 100)
		{
			throw new ArgumentOutOfRangeException("samples", $"Use 1 to {100} samples.");
		}
		if (interval < TimeSpan.Zero || interval > MaxInterval)
		{
			throw new ArgumentOutOfRangeException("interval", "Interval must be between 0 and 5 seconds.");
		}
		if (timeout < MinTimeout || timeout > MaxTimeout)
		{
			throw new ArgumentOutOfRangeException("timeout", "Timeout must be between 100 ms and 10 s.");
		}
		DateTimeOffset started = DateTimeOffset.UtcNow;
		List<double?> rtts = new List<double?>(samples);
		List<ProbeStatus> statuses = new List<ProbeStatus>(samples);
		for (int i = 0; i < samples; i++)
		{
			ct.ThrowIfCancellationRequested();
			ProbeResult probeResult = await _probe.ProbeAsync(target, timeout, ct).ConfigureAwait(continueOnCapturedContext: false);
			statuses.Add(probeResult.Status);
			rtts.Add((probeResult.Status == ProbeStatus.Reply) ? probeResult.RttMs : null);
			if (i < samples - 1 && interval > TimeSpan.Zero)
			{
				await Task.Delay(interval, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		LatencyStats latencyStats = LatencyStats.FromSamples(rtts);
		MeasurementKind kind = ((latencyStats.Received <= 0) ? MeasurementKind.Unavailable : MeasurementKind.Measured);
		return new PingTestResult(target, started, samples, latencyStats, statuses, kind, "ICMP echo to " + target);
	}
}
