using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VznBooster.Core.Commands;
using VznBooster.Core.Logging;

namespace VznBooster.Core.Networking;

public sealed class NetworkFixService
{
	public static readonly IReadOnlyList<string> FixIds = new string[4] { "net.dns-flush", "net.dhcp-renew", "net.winsock-reset", "net.ip-reset" };

	private readonly SystemOperationExecutor _executor;

	private readonly NetworkDiagnosticService _diagnostics;

	private readonly TimeSpan _settle;

	public NetworkFixService(SystemOperationExecutor executor, NetworkDiagnosticService diagnostics, TimeSpan? settle = null)
	{
		_executor = executor ?? throw new ArgumentNullException("executor");
		_diagnostics = diagnostics ?? throw new ArgumentNullException("diagnostics");
		_settle = settle ?? TimeSpan.FromSeconds(4.0);
	}

	public async Task<FixOutcome> ApplyAsync(string fixId, bool userConfirmed, CancellationToken ct = default(CancellationToken))
	{
		if (!FixIds.Contains(fixId) || !OperationCatalog.TryGet(fixId, out AllowedOperation op))
		{
			throw new ArgumentException("Correção desconhecida: " + fixId, "fixId");
		}
		ConnectionSnapshot before = null;
		if (userConfirmed && !op.RequiresRestart)
		{
			before = await _diagnostics.CaptureAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		}
		OperationLogEntry entry = await _executor.ExecuteAsync(fixId, userConfirmed, null, ct).ConfigureAwait(continueOnCapturedContext: false);
		if (entry.Result != 0)
		{
			return new FixOutcome(entry, before, null, entry.Result switch
			{
				OperationResult.Refused => entry.StdErr ?? "A operação foi recusada.", 
				OperationResult.Cancelled => "A operação foi cancelada.", 
				_ => ("O comando não foi concluído com sucesso. " + entry.StdErr).Trim(), 
			});
		}
		if (op.RequiresRestart)
		{
			return new FixOutcome(entry, null, null, "O comando foi concluído. Esta correção só tem efeito completo depois de REINICIAR o computador, por isso não há comparação antes/depois agora.");
		}
		await Task.Delay(_settle, ct).ConfigureAwait(continueOnCapturedContext: false);
		ConnectionSnapshot after = await _diagnostics.CaptureAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		return new FixOutcome(entry, before, after, Compare(before, after));
	}

	public static string Compare(ConnectionSnapshot? before, ConnectionSnapshot? after)
	{
		if ((object)before == null || (object)after == null)
		{
			return "Não foi possível comparar antes e depois. O comando ter terminado com sucesso não prova melhora. Diferenças pequenas podem ser variação normal entre medições (poucas amostras, horários diferentes); o aplicativo não atribui causa a elas.";
		}
		List<string> list = new List<string>
		{
			$"Gateway — latência média: {Ms(before.Gateway?.AvgMs)} → {Ms(after.Gateway?.AvgMs)}; jitter: {Ms(before.Gateway?.JitterMs)} → {Ms(after.Gateway?.JitterMs)}; perda: {Loss(before.Gateway)} → {Loss(after.Gateway)}.",
			$"DNS configurado — tempo médio: {Ms(before.Dns?.AvgMs)} → {Ms(after.Dns?.AvgMs)}; respostas: {Loss(before.Dns)} → {Loss(after.Dns)}.",
			$"Medições: antes às {before.CapturedUtc.ToLocalTime():HH:mm:ss}, depois às {after.CapturedUtc.ToLocalTime():HH:mm:ss}."
		};
		if (before.VpnProxy.VpnLikely != after.VpnProxy.VpnLikely)
		{
			list.Add("Atenção: o indício de VPN mudou entre as medições, o que compromete a comparação.");
		}
		list.Add("O comando ter terminado com sucesso não prova melhora. Diferenças pequenas podem ser variação normal entre medições (poucas amostras, horários diferentes); o aplicativo não atribui causa a elas.");
		return string.Join("\n", list);
		static string Loss(LatencyStats? s)
		{
			if ((object)s != null)
			{
				return $"{s.LossPercent:0.#}% ({s.Received}/{s.Sent})";
			}
			return "indisponível";
		}
		static string Ms(double? v)
		{
			if (v.HasValue)
			{
				return $"{v:0.0} ms";
			}
			return "indisponível";
		}
	}
}
