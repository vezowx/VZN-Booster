using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace VznBooster.Core.Networking;

public sealed class GameNetworkService
{
	public const int MaxSamples = 30;

	private readonly ITcpProbe _probe;

	public GameNetworkService(ITcpProbe probe)
	{
		_probe = probe ?? throw new ArgumentNullException("probe");
	}

	public async Task<GameNetworkResult> RunAsync(GameProfile game, GameRegion region, int samples, TimeSpan interval, TimeSpan timeout, CancellationToken ct = default(CancellationToken))
	{
		ArgumentNullException.ThrowIfNull(game, "game");
		ArgumentNullException.ThrowIfNull(region, "region");
		if (!game.Regions.Contains(region))
		{
			throw new ArgumentException("The region does not belong to this game.", "region");
		}
		if (samples < 1 || samples > 30)
		{
			throw new ArgumentOutOfRangeException("samples", $"Use 1 to {30} samples.");
		}
		if (interval < TimeSpan.Zero || interval > TimeSpan.FromSeconds(5.0))
		{
			throw new ArgumentOutOfRangeException("interval");
		}
		if (timeout < TimeSpan.FromMilliseconds(200.0) || timeout > TimeSpan.FromSeconds(10.0))
		{
			throw new ArgumentOutOfRangeException("timeout");
		}
		DateTimeOffset started = DateTimeOffset.UtcNow;
		List<double?> rtts = new List<double?>(samples);
		for (int i = 0; i < samples; i++)
		{
			ct.ThrowIfCancellationRequested();
			TcpProbeResult tcpProbeResult = await _probe.ConnectAsync(region.Host, 443, timeout, ct).ConfigureAwait(continueOnCapturedContext: false);
			rtts.Add((tcpProbeResult.Status == TcpProbeStatus.Connected) ? tcpProbeResult.Ms : null);
			if (i < samples - 1 && interval > TimeSpan.Zero)
			{
				await Task.Delay(interval, ct).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		LatencyStats latencyStats = LatencyStats.FromSamples(rtts);
		MeasurementKind kind = ((latencyStats.Received > 0) ? MeasurementKind.Estimated : MeasurementKind.Unavailable);
		List<string> notes = new List<string>
		{
			game.Disclaimer,
			$"The measured target is a public AWS regional endpoint ({region.Host}), used only as a proximity reference: {region.Reference}.",
			"Real match ping can differ. It depends on the server the game picks, routing, congestion, Wi-Fi and your provider."
		};
		return new GameNetworkResult(game, region, started, samples, latencyStats, kind, $"TCP handshake (port {443}) to the AWS regional endpoint. INDIRECT ESTIMATE", "Low", notes);
	}
}
