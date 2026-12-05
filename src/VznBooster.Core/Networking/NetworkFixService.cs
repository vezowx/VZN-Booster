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
			throw new ArgumentException("Unknown fix: " + fixId, "fixId");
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
				OperationResult.Refused => entry.StdErr ?? "The operation was refused.", 
				OperationResult.Cancelled => "The operation was cancelled.", 
				_ => ("The command did not complete successfully. " + entry.StdErr).Trim(), 
			});
		}
		if (op.RequiresRestart)
		{
			return new FixOutcome(entry, null, null, "The command finished. This fix only takes full effect after you RESTART the computer, so there is no before and after comparison now.");
		}
		await Task.Delay(_settle, ct).ConfigureAwait(continueOnCapturedContext: false);
		ConnectionSnapshot after = await _diagnostics.CaptureAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
		return new FixOutcome(entry, before, after, Compare(before, after));
	}

	public static string Compare(ConnectionSnapshot? before, ConnectionSnapshot? after)
	{
		if ((object)before == null || (object)after == null)
		{
			return "Could not compare before and after. A command that finished successfully does not prove an improvement. Small differences can be normal variation between measurements (few samples, different times). The app does not attribute a cause to them.";
		}
		List<string> list = new List<string>
		{
			$"Gateway average latency: {Ms(before.Gateway?.AvgMs)} → {Ms(after.Gateway?.AvgMs)}. Jitter: {Ms(before.Gateway?.JitterMs)} → {Ms(after.Gateway?.JitterMs)}. Loss: {Loss(before.Gateway)} → {Loss(after.Gateway)}.",
			$"Configured DNS average time: {Ms(before.Dns?.AvgMs)} → {Ms(after.Dns?.AvgMs)}. Replies: {Loss(before.Dns)} → {Loss(after.Dns)}.",
			$"Measured before at {before.CapturedUtc.ToLocalTime():HH:mm:ss}, after at {after.CapturedUtc.ToLocalTime():HH:mm:ss}."
		};
		if (before.VpnProxy.VpnLikely != after.VpnProxy.VpnLikely)
		{
			list.Add("Note: the VPN signal changed between measurements, which weakens the comparison.");
		}
		list.Add("A command that finished successfully does not prove an improvement. Small differences can be normal variation between measurements (few samples, different times). The app does not attribute a cause to them.");
		return string.Join("\n", list);
		static string Loss(LatencyStats? s)
		{
			if ((object)s != null)
			{
				return $"{s.LossPercent:0.#}% ({s.Received}/{s.Sent})";
			}
			return "unavailable";
		}
		static string Ms(double? v)
		{
			if (v.HasValue)
			{
				return $"{v:0.0} ms";
			}
			return "unavailable";
		}
	}
}
