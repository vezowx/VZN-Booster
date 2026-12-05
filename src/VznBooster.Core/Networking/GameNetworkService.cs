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
			throw new ArgumentException("A região não pertence ao jogo informado.", "region");
		}
		if (samples < 1 || samples > 30)
		{
			throw new ArgumentOutOfRangeException("samples", $"Use de 1 a {30} amostras.");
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
			$"O destino medido é um endpoint regional público da AWS ({region.Host}), usado só como referência de proximidade: {region.Reference}.",
			"O ping real da partida pode ser diferente: depende do servidor escolhido pelo jogo, do roteamento, do congestionamento, do Wi-Fi e do provedor."
		};
		return new GameNetworkResult(game, region, started, samples, latencyStats, kind, $"Handshake TCP (porta {443}) até o endpoint regional da AWS — ESTIMATIVA INDIRETA", "Baixa", notes);
	}
}
